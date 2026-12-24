using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SocialMedia.Api.Domain;
using Xunit.Abstractions;

namespace SocialMedia.Tests.Integration;

public sealed class SuggestionsMeasurementTests(ITestOutputHelper output) : ApiTest
{
    private readonly RankingCounter counter = new();
    protected override DbCommandInterceptor CommandInterceptor => counter;

    protected override void ConfigureHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("TrafficLimits:Search", "500");
        builder.UseSetting("TrafficLimits:Global", "2000");
    }

    [Fact]
    public async Task Measure_uncached_suggestions_with_a_reproducible_graph()
    {
        var (sparse, sparseClient, _) = await Register("measure_sparse");
        var (dense, denseClient, _) = await Register("measure_dense");
        var random = new Random(731);
        var users = Enumerable.Range(1, 200).Select(index => new AppUser
        {
            Id = new Guid(index, 0, 0, new byte[8]),
            UserName = $"synthetic{index}", NormalizedUserName = $"SYNTHETIC{index}",
            DisplayName = $"Synthetic {index}", Bio = "", CreatedAt = DateTimeOffset.UnixEpoch
        }).ToArray();
        var edges = new HashSet<(Guid From, Guid To)>();
        foreach (var user in users)
            foreach (var other in users.OrderBy(_ => random.Next()).Take(20))
                if (user.Id != other.Id) edges.Add((user.Id, other.Id));
        foreach (var user in users.Take(5)) edges.Add((sparse.Id, user.Id));
        foreach (var user in users.Take(100)) edges.Add((dense.Id, user.Id));
        await InDb(async db =>
        {
            db.Users.AddRange(users);
            db.Follows.AddRange(edges.Select(edge => new Follow
            {
                FollowerId = edge.From, FolloweeId = edge.To, CreatedAt = DateTimeOffset.UnixEpoch
            }));
            await db.SaveChangesAsync();
        });

        output.WriteLine($"seed=731 users={users.Length + 2} follows={edges.Count}");
        foreach (var (name, client, size) in new[]
        {
            ("sparse", sparseClient, 4), ("dense", denseClient, 20)
        })
        {
            var path = $"/users/suggestions?page=1&pageSize={size}";
            await Expect(client, "GET", path, 200);
            counter.Reset();
            var durations = new List<double>();
            for (var i = 0; i < 100; i++)
            {
                var start = Stopwatch.GetTimestamp();
                await Expect(client, "GET", path, 200);
                durations.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            var ranks = counter.Durations.ToArray();
            durations.Sort();
            Array.Sort(ranks);
            Assert.Equal(100, ranks.Length);
            Assert.Equal(100, counter.Sessions);
            output.WriteLine($"{name} size={size} n=100 HTTP p50={durations[49]:F2}ms p95={durations[94]:F2}ms; SQL p50={ranks[49]:F2}ms p95={ranks[94]:F2}ms; ranking={ranks.Length}; session={counter.Sessions}");
        }
        var planQuery = counter.LastRanking ?? throw new InvalidOperationException("Ranking query was not captured.");
        await InDb(async db =>
        {
            await db.Database.OpenConnectionAsync();
            await using var explain = db.Database.GetDbConnection().CreateCommand();
            explain.CommandText = "EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) " + planQuery.Text;
            foreach (var captured in planQuery.Parameters)
            {
                var parameter = explain.CreateParameter();
                parameter.ParameterName = captured.Name;
                parameter.DbType = captured.Type;
                parameter.Value = captured.Value;
                explain.Parameters.Add(parameter);
            }
            using var plan = JsonDocument.Parse((await explain.ExecuteScalarAsync())!.ToString()!);
            var result = plan.RootElement[0];
            var root = result.GetProperty("Plan");
            output.WriteLine($"EXPLAIN node={root.GetProperty("Node Type").GetString()} execution={result.GetProperty("Execution Time").GetDouble():F2}ms shared-hit={root.GetProperty("Shared Hit Blocks").GetInt32()} shared-read={root.GetProperty("Shared Read Blocks").GetInt32()}");
        });

        var newcomers = new List<HttpClient>();
        for (var i = 0; i < 6; i++)
        {
            var (newcomer, client, _) = await Register("measure_new_" + i);
            var targets = users.Skip(i * 5).Take(3 + i * 15).ToArray();
            await InDb(async db =>
            {
                db.Follows.AddRange(targets.Select(user => new Follow
                {
                    FollowerId = newcomer.Id, FolloweeId = user.Id, CreatedAt = DateTimeOffset.UnixEpoch
                }));
                await db.SaveChangesAsync();
            });
            newcomers.Add(client);
        }
        counter.Reset();
        var firstLook = await Task.WhenAll(newcomers.Select(async (client, index) =>
        {
            var start = Stopwatch.GetTimestamp();
            await Expect(client, "GET", $"/users/suggestions?pageSize={(index % 2 == 0 ? 4 : 20)}", 200);
            return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }));
        Assert.Equal(6, counter.Durations.Count);
        Assert.Equal(6, counter.Sessions);
        Array.Sort(firstLook);
        output.WriteLine($"first-look 6 distinct users concurrency=6 HTTP median={firstLook[2]:F2}ms max={firstLook[5]:F2}ms; ranking={counter.Durations.Count}; session={counter.Sessions}");

        // Alternate sessions and graph mutations to estimate the effect of invalidation.
        counter.Reset();
        var mixedTimes = new List<double>();
        for (var i = 0; i < 10; i++)
        {
            var target = users[150 + i].Id;
            await Expect(sparseClient, "PUT", $"/users/{target}/follow", 204);
            await Expect(denseClient, "PUT", $"/users/{target}/block", 204);
            var start = Stopwatch.GetTimestamp();
            await Expect(sparseClient, "GET", "/users/suggestions?pageSize=4", 200);
            await Expect(denseClient, "GET", "/users/suggestions?pageSize=20", 200);
            mixedTimes.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds / 2);
            await Expect(denseClient, "DELETE", $"/users/{target}/block", 204);
            await Post(sparseClient, "measurement post");
        }
        Assert.Equal(20, counter.Durations.Count);
        mixedTimes.Sort();
        output.WriteLine($"mixed n=20 HTTP average-pair p50={mixedTimes[4]:F2}ms p95={mixedTimes[9]:F2}ms, rankings={counter.Durations.Count}; 30 graph writes and 10 posts.");
    }

    private sealed record CapturedParameter(string Name, DbType Type, object Value);
    private sealed record CapturedQuery(string Text, CapturedParameter[] Parameters);

    private sealed class RankingCounter : DbCommandInterceptor
    {
        public ConcurrentQueue<double> Durations { get; } = new();
        private int sessions;
        public int Sessions => Volatile.Read(ref sessions);
        public CapturedQuery? LastRanking { get; private set; }
        public void Reset() { Durations.Clear(); Interlocked.Exchange(ref sessions, 0); }
        public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("\"Follows\"") && command.CommandText.Contains("ORDER BY"))
            {
                Durations.Enqueue(eventData.Duration.TotalMilliseconds);
                LastRanking = new CapturedQuery(command.CommandText, command.Parameters.Cast<DbParameter>()
                    .Select(parameter => new CapturedParameter(parameter.ParameterName, parameter.DbType, parameter.Value ?? DBNull.Value)).ToArray());
            }
            if (command.CommandText.Contains("\"Sessions\"")) Interlocked.Increment(ref sessions);
            return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
        }
    }
}
