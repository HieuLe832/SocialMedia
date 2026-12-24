using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Features.Auth;
using SocialMedia.Api.Features.Posts;

namespace SocialMedia.Tests.Integration;

public sealed class ProductionProtectionTests : ApiTest
{
    protected override void ConfigureHost(IWebHostBuilder builder)
    {
        builder.UseSetting("TrafficLimits:Posts", "2");
        builder.UseSetting("TrafficLimits:Login", "3");
        builder.UseSetting("Operations:Port", "8081");
    }

    [Fact]
    public async Task Write_limit_is_shared_between_sessions_but_isolated_between_users()
    {
        var (account, alice, _) = await Register("limit_alice");
        var (_, bob, _) = await Register("limit_bob");
        var second = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest("limit_alice", Password));
        var alternate = Client(second.AccessToken);
        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(i =>
            (i % 2 == 0 ? alice : alternate).PostAsJsonAsync(Api + "/posts", new WritePostRequest($"post {i}"))));
        try
        {
            Assert.Equal(new[] { 201, 201, 429, 429 }, responses.Select(r => (int)r.StatusCode).Order());
            foreach (var rejected in responses.Where(r => (int)r.StatusCode == 429))
            {
                Assert.NotNull(rejected.Headers.RetryAfter);
                Assert.True(rejected.Headers.CacheControl?.NoStore == true);
                using var problem = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync());
                Assert.Equal("rate_limited", problem.RootElement.GetProperty("code").GetString());
            }
            Assert.Equal(2, await InDb(db => db.Posts.CountAsync(post => post.AuthorId == account.Id)));
            await Post(bob);
            using var logout = await Send(alice, "POST", "/auth/logout", 204, csrf: true);
        }
        finally
        {
            foreach (var response in responses) response.Dispose();
        }
    }

    [Fact]
    public async Task Login_limit_rejects_spoofed_forwarding_and_does_not_block_logout()
    {
        var (_, alice, _) = await Register("forward_limit");
        for (var i = 0; i < 2; i++)
        {
            using var login = await Send(Client(), "POST", "/auth/login", 200, new LoginRequest("forward_limit", Password));
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, Api + "/auth/login");
        request.Headers.Add("X-Forwarded-For", "203.0.113.123");
        request.Content = JsonContent.Create(new LoginRequest("forward_limit", Password));
        using var rejected = await Client().SendAsync(request);
        Assert.Equal(429, (int)rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
        using var logout = await Send(alice, "POST", "/auth/logout", 204, csrf: true);
    }

    [Fact]
    public async Task Health_uses_actual_local_port_and_readiness_detects_missing_schema()
    {
        async Task<int> Probe(string path, int port, string host = "localhost")
        {
            var response = await Server.SendAsync(context =>
            {
                context.Request.Method = "GET";
                context.Request.Path = path;
                context.Request.Host = new(host);
                context.Connection.LocalPort = port;
            });
            return response.Response.StatusCode;
        }
        Assert.Equal(404, await Probe("/health/live", 8080, "localhost:8081"));
        Assert.Equal(200, await Probe("/health/live", 8081));
        Assert.Equal(200, await Probe("/health/ready", 8081));
        await InDb(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Sessions\" RENAME TO \"TemporarySessions\""));
        try
        {
            Assert.Equal(200, await Probe("/health/live", 8081));
            Assert.Equal(503, await Probe("/health/ready", 8081));
        }
        finally
        {
            await InDb(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE \"TemporarySessions\" RENAME TO \"Sessions\""));
        }
        Assert.Equal(200, await Probe("/health/ready", 8081));
    }
}
