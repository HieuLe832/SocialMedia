using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SocialMedia.Api.Features.Auth;

namespace SocialMedia.Tests.Integration;

public sealed class ProductionHttpTests : ApiTest
{
    private readonly Collector logs = new();

    protected override void ConfigureHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Logging:LogLevel:Default", "Information");
        builder.ConfigureLogging(logging => logging.AddProvider(logs));
    }

    [Fact]
    public async Task Concurrent_requests_have_distinct_trace_ids_and_one_safe_summary_each()
    {
        var (_, client, _) = await Register("trace_person");
        var responses = await Task.WhenAll(
            client.GetAsync(Api + "/users/me"),
            client.GetAsync(Api + "/users?query=unique-secret-search"),
            Client().GetAsync(Api + "/unknown-unique-secret-path"),
            Client().GetAsync(Api + "/users/me"));
        try
        {
            var ids = responses.Select(response => Assert.Single(response.Headers.GetValues("X-Trace-Id"))).ToArray();
            Assert.Equal(ids.Length, ids.Distinct().Count());
            for (var i = 0; i < responses.Length; i++)
            {
                var log = Assert.Single(logs.Entries, entry =>
                    entry.Category == "SocialMedia.Api.Infrastructure.RequestSummaryMiddleware" &&
                    entry.Fields.TryGetValue("TraceId", out var trace) && Equals(trace, ids[i]));
                Assert.Equal((int)responses[i].StatusCode, log.Fields["StatusCode"]);
                if ((int)responses[i].StatusCode >= 400)
                {
                    using var body = JsonDocument.Parse(await responses[i].Content.ReadAsStringAsync());
                    Assert.Equal(ids[i], body.RootElement.GetProperty("traceId").GetString());
                }
            }
            Assert.DoesNotContain(logs.Entries, entry => entry.Message.Contains("unique-secret", StringComparison.Ordinal));
        }
        finally
        {
            foreach (var response in responses) response.Dispose();
        }
    }

    [Fact]
    public async Task Api_responses_are_never_stored_in_http_cache()
    {
        var (_, client, _) = await Register("cache_person");
        using var ok = await Send(client, "GET", "/users/me", 200);
        using var unauthorized = await Send(Client(), "GET", "/users/me", 401);
        using var forbidden = await Send(Client(), "POST", "/auth/refresh", 403);
        using var missing = await Send(Client(), "GET", "/missing", 404);
        using var logout = await Send(client, "POST", "/auth/logout", 204, csrf: true);
        foreach (var response in new[] { ok, unauthorized, forbidden, missing, logout })
            Assert.True(response.Headers.CacheControl?.NoStore == true);
    }

    [Fact]
    public async Task Avatar_validators_require_revalidation_and_old_urls_are_removed()
    {
        var (_, client, _) = await Register("avatar_cache");
        async Task<string> Upload()
        {
            using var form = new MultipartFormDataContent();
            using var image = new ByteArrayContent(Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2WQAAAAASUVORK5CYII="));
            image.Headers.ContentType = new("image/png");
            form.Add(image, "image", "avatar.png");
            using var response = await Send(client, "PUT", "/users/me/avatar", 200, form);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return body.RootElement.GetProperty("avatarUrl").GetString()!;
        }
        var previous = await Upload();
        using var first = await client.GetAsync(previous);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.NotNull(first.Headers.ETag);
        Assert.True(first.Headers.CacheControl?.Private == true);
        Assert.True(first.Headers.CacheControl?.NoCache == true);
        Assert.Equal("nosniff", Assert.Single(first.Headers.GetValues("X-Content-Type-Options")));

        async Task<HttpResponseMessage> Validate()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, previous);
            request.Headers.IfNoneMatch.Add(first.Headers.ETag!);
            return await client.SendAsync(request);
        }
        using var unchanged = await Validate();
        Assert.Equal(HttpStatusCode.NotModified, unchanged.StatusCode);
        Assert.Empty(await unchanged.Content.ReadAsByteArrayAsync());
        var current = await Upload();
        Assert.NotEqual(previous, current);
        using var deleted = await Validate();
        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        Assert.True(deleted.Headers.CacheControl?.Private == true);
        Assert.True(deleted.Headers.CacheControl?.NoCache == true);
        Assert.Equal("nosniff", Assert.Single(deleted.Headers.GetValues("X-Content-Type-Options")));
        using var newer = await client.GetAsync(current);
        Assert.Equal(HttpStatusCode.OK, newer.StatusCode);
    }

    [Fact]
    public async Task Session_revocation_event_is_written_only_after_success()
    {
        var (_, client, _) = await Register("revoke_log");
        var sessions = await Json<SessionResponse[]>(client, "GET", "/auth/sessions", 200);
        var id = Assert.Single(sessions).Id;
        using var missing = await Send(client, "DELETE", "/auth/sessions/" + Guid.NewGuid(), 404);
        Assert.DoesNotContain(logs.Entries, entry => entry.Message.Contains("SessionRevoked", StringComparison.Ordinal));
        using var revoked = await Send(client, "DELETE", "/auth/sessions/" + id, 204);
        Assert.Single(logs.Entries, entry => entry.Message.Contains("SessionRevoked", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Unexpected_database_error_is_generic_and_correlated()
    {
        var (_, client, _) = await Register("failure_person");
        await InDb(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Sessions\" RENAME TO \"MissingSessions\""));
        try
        {
            using var response = await Send(client, "GET", "/users/me", 500);
            var id = Assert.Single(response.Headers.GetValues("X-Trace-Id"));
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(id, body.RootElement.GetProperty("traceId").GetString());
            Assert.DoesNotContain("Sessions", body.RootElement.ToString());
            Assert.True(response.Headers.CacheControl?.NoStore == true);
            Assert.Contains(logs.Entries, entry => entry.Category == "SocialMedia.Api.Infrastructure.RequestSummaryMiddleware" &&
                entry.Fields.TryGetValue("TraceId", out var trace) && Equals(trace, id) && entry.Level == LogLevel.Error);
        }
        finally
        {
            await InDb(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE \"MissingSessions\" RENAME TO \"Sessions\""));
        }
    }

    private sealed class Collector : ILoggerProvider
    {
        public ConcurrentQueue<Entry> Entries { get; } = new();
        public ILogger CreateLogger(string categoryName) => new Sink(categoryName, Entries);
        public void Dispose() { }
    }

    private sealed record Entry(string Category, LogLevel Level, string Message, Dictionary<string, object?> Fields);

    private sealed class Sink(string category, ConcurrentQueue<Entry> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var fields = (state as IEnumerable<KeyValuePair<string, object?>>)?.ToDictionary() ?? [];
            entries.Enqueue(new(category, logLevel, formatter(state, exception), fields));
        }
    }
}
