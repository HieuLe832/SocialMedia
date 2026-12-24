using System.Data.Common;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SocialMedia.Application.Auth;
using SocialMedia.Api.Features.Auth;

namespace SocialMedia.Tests.Integration;

public sealed class SystemActivityTests : ApiTest
{
    private readonly PostCommandGate gate = new();
    protected override DbCommandInterceptor CommandInterceptor => gate;

    [Fact]
    public async Task Events_arrive_before_an_inflight_response_and_concurrent_requests_remain_correlated()
    {
        var (_, author, _) = await Register("live_concurrent");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var socket = await Connect(timeout.Token);
        gate.Arm();
        var firstRequest = Post(author, "First live post");
        Task<SocialMedia.Api.Features.Posts.PostResponse>? secondRequest = null;
        try
        {
            await gate.Entered.Task.WaitAsync(timeout.Token);
            var events = await ReadEvents(socket, items => items.Any(item =>
                item.GetProperty("operation").GetString() == "EfPostWrites.CreateAsync"), timeout.Token);
            var firstId = events.First().GetProperty("requestId").GetString();
            Assert.False(firstRequest.IsCompleted);
            secondRequest = Post(author, "Second live post");
            var secondEvents = await ReadEvents(socket, items => items.Any(item =>
                item.GetProperty("phase").GetString() == "completed"), timeout.Token);
            var completed = Assert.Single(secondEvents, item => item.GetProperty("phase").GetString() == "completed");
            Assert.NotEqual(firstId, completed.GetProperty("requestId").GetString());
            Assert.False(firstRequest.IsCompleted);
            Assert.All(secondEvents.GroupBy(item => item.GetProperty("requestId").GetString()), group =>
                Assert.Equal(group.Select(item => item.GetProperty("sequence").GetInt32()).Order(), group.Select(item => item.GetProperty("sequence").GetInt32())));
        }
        finally
        {
            gate.Release.TrySetResult();
            await firstRequest;
            if (secondRequest is not null) await secondRequest;
        }
    }

    [Fact]
    public async Task A_live_subscriber_receives_the_layers_actually_executed_by_a_post_request()
    {
        var (_, author, _) = await Register("live_author");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var socket = await Connect(timeout.Token);
        await Post(author, "Live example (private payload)");
        var events = await ReadRequest(socket, "POST", "/api/v1/posts", timeout.Token);
        Assert.Equal("api", events[0].GetProperty("layer").GetString());
        var operations = events.Select(item => item.GetProperty("operation").GetString()).ToList();
        Assert.Contains("PostsController.Create", operations);
        Assert.Contains("PostCommands.CreateAsync", operations);
        Assert.Contains("ContentRules.TryNormalize", operations);
        Assert.Contains("EfPostWrites.CreateAsync", operations);
        Assert.Contains("PostgreSQL command", operations);
        Assert.True(operations.IndexOf("PostsController.Create") < operations.IndexOf("PostCommands.CreateAsync"));
        Assert.True(operations.IndexOf("PostCommands.CreateAsync") < operations.IndexOf("ContentRules.TryNormalize"));
        Assert.True(operations.IndexOf("ContentRules.TryNormalize") < operations.IndexOf("EfPostWrites.CreateAsync"));
        Assert.Equal(201, events[^1].GetProperty("status").GetInt32());
        Assert.Equal(Enumerable.Range(1, events.Count), events.Select(item => item.GetProperty("sequence").GetInt32()));
        Assert.Equal("application", events.Single(item => item.GetProperty("operation").GetString() == "ContentRules.TryNormalize").GetProperty("from").GetString());
        Assert.Contains(events, item => item.GetProperty("layer").GetString() == "postgres" && item.GetProperty("from").GetString() == "infrastructure");
        Assert.DoesNotContain("private payload", string.Join(" ", events.Select(item => item.GetRawText())));

        await Expect(Client(), "POST", "/posts", 401);
        var rejected = await ReadRequest(socket, "POST", "/api/v1/posts", timeout.Token);
        Assert.All(rejected, item => Assert.Equal("api", item.GetProperty("layer").GetString()));
        Assert.Equal(401, rejected[^1].GetProperty("status").GetInt32());

        await Expect(author, "POST", "/posts", 400, new { content = "before\u0000after" });
        var invalid = await ReadRequest(socket, "POST", "/api/v1/posts", timeout.Token);
        Assert.Contains(invalid, item => item.GetProperty("operation").GetString() == "ContentRules.TryNormalize");
        Assert.DoesNotContain(invalid, item => item.GetProperty("operation").GetString() == "EfPostWrites.CreateAsync");
        Assert.Equal(400, invalid[^1].GetProperty("status").GetInt32());
    }

    private async Task<WebSocket> Connect(CancellationToken cancellationToken)
    {
        var socket = await Server.CreateWebSocketClient().ConnectAsync(new Uri("ws://localhost/api/system/activity"), cancellationToken);
        await socket.SendAsync(Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e"), WebSocketMessageType.Text, true, cancellationToken);
        var handshake = await Receive(socket, cancellationToken);
        Assert.Equal("{}", handshake.TrimEnd('\u001e'));
        return socket;
    }

    private static async Task<string> Receive(WebSocket socket, CancellationToken cancellationToken)
    {
        using var message = new MemoryStream();
        var buffer = new byte[8192];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
            Assert.Equal(WebSocketMessageType.Text, result.MessageType);
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return Encoding.UTF8.GetString(message.ToArray());
    }

    private static async Task<List<JsonElement>> ReadRequest(WebSocket socket, string method, string route, CancellationToken cancellationToken)
    {
        var events = await ReadEvents(socket, items => items.Any(item => item.GetProperty("phase").GetString() == "completed" &&
            item.GetProperty("method").GetString() == method && item.GetProperty("route").GetString() == route), cancellationToken);
        var completed = events.Last(item => item.GetProperty("phase").GetString() == "completed" &&
            item.GetProperty("method").GetString() == method && item.GetProperty("route").GetString() == route);
        return events.Where(item => item.GetProperty("requestId").GetString() == completed.GetProperty("requestId").GetString()).ToList();
    }

    private static async Task<List<JsonElement>> ReadEvents(WebSocket socket, Func<List<JsonElement>, bool> stop, CancellationToken cancellationToken)
    {
        var events = new List<JsonElement>();
        while (!stop(events))
        {
            foreach (var frame in (await Receive(socket, cancellationToken)).Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
            {
                using var document = JsonDocument.Parse(frame);
                var root = document.RootElement;
                if (root.TryGetProperty("target", out var target) && target.GetString() == "Activity")
                    events.Add(root.GetProperty("arguments")[0].Clone());
            }
        }
        return events;
    }

    private sealed class PostCommandGate : DbCommandInterceptor
    {
        private int armed;
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Arm() => Interlocked.Exchange(ref armed, 1);

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO \"Posts\"") && Interlocked.Exchange(ref armed, 0) == 1)
            {
                Entered.TrySetResult();
                await Release.Task.WaitAsync(cancellationToken);
            }
            return result;
        }
    }

}

public sealed class ProtectedSystemActivityTests : ApiTest
{
    protected override void ConfigureHost(IWebHostBuilder builder) => builder.UseSetting("SystemActivity:AllowAnonymous", "false");

    [Fact]
    public async Task Restricted_hub_requires_a_moderator()
    {
        const string negotiate = "/api/system/activity/negotiate?negotiateVersion=1";
        using var anonymous = await Client().PostAsync(negotiate, null);
        Assert.Equal(401, (int)anonymous.StatusCode);
        var (_, user, _) = await Register("live_member");
        using var forbidden = await user.PostAsync(negotiate, null);
        Assert.Equal(403, (int)forbidden.StatusCode);
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IModeratorProvisioning>().GrantAsync("live_member");
        var auth = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest("live_member", Password));
        using var allowed = await Client(auth.AccessToken).PostAsync(negotiate, null);
        Assert.Equal(200, (int)allowed.StatusCode);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var socket = await Server.CreateWebSocketClient().ConnectAsync(
            new Uri("ws://localhost/api/system/activity?access_token=" + auth.AccessToken), timeout.Token);
        Assert.Equal(WebSocketState.Open, socket.State);
    }
}
