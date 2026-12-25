using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Domain;

namespace SocialMedia.Tests.Integration;

public sealed class PresenceTests : ApiTest
{
    protected override void ConfigureHost(IWebHostBuilder builder) =>
        builder.UseSetting("Presence:GraceSeconds", "0");

    [Fact]
    public async Task Presence_is_shared_only_between_allowed_users()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var alice = await Register("alice");
        var bob = await Register("bob");
        var carol = await Register("carol");
        (await alice.Http.PutAsync($"{Api}/users/{bob.Account.Id}/follow", null)).EnsureSuccessStatusCode();
        (await bob.Http.PutAsync($"{Api}/users/{alice.Account.Id}/follow", null)).EnsureSuccessStatusCode();

        using var first = await Connect(alice.Auth.AccessToken, timeout.Token);
        var initial = Assert.Single((await Snapshot(first, timeout.Token)).EnumerateArray());
        Assert.Equal(bob.Account.Id, initial.GetProperty("userId").GetGuid());
        Assert.False(initial.GetProperty("online").GetBoolean());

        using var second = await Connect(bob.Auth.AccessToken, timeout.Token);
        var online = await ReadChange(first, timeout.Token);
        Assert.Equal(bob.Account.Id, online.GetProperty("userId").GetGuid());
        Assert.True(online.GetProperty("online").GetBoolean());

        await second.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
        var offline = await ReadChange(first, timeout.Token);
        Assert.False(offline.GetProperty("online").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, offline.GetProperty("lastSeenAt").ValueKind);
        Assert.NotNull(await InDb(db => db.Users.Where(user => user.Id == bob.Account.Id)
            .Select(user => user.LastSeenAt).SingleAsync()));

        using var stranger = await Connect(carol.Auth.AccessToken, timeout.Token);
        Assert.Empty((await Snapshot(stranger, timeout.Token)).EnumerateArray());

        await InDb(async db =>
        {
            db.Blocks.Add(new Block { BlockerId = alice.Account.Id, BlockedId = bob.Account.Id, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        });
        Assert.Empty((await Snapshot(first, timeout.Token)).EnumerateArray());
    }

    private async Task<WebSocket> Connect(string token, CancellationToken cancellationToken)
    {
        var uri = new Uri("ws://localhost/api/presence?access_token=" + Uri.EscapeDataString(token));
        var socket = await Server.CreateWebSocketClient().ConnectAsync(uri, cancellationToken);
        await Write(socket, "{\"protocol\":\"json\",\"version\":1}", cancellationToken);
        await Read(socket, cancellationToken);
        return socket;
    }

    private static Task Write(WebSocket socket, string message, CancellationToken cancellationToken) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(message + "\u001e"), WebSocketMessageType.Text, true, cancellationToken);

    // Reads one record at a time so that records sharing a frame are not lost.
    private static async Task<JsonElement> Read(WebSocket socket, CancellationToken cancellationToken)
    {
        var bytes = new List<byte>();
        var next = new byte[1];
        while (true)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(next), cancellationToken);
            Assert.Equal(WebSocketMessageType.Text, result.MessageType);
            if (result.Count == 0)
                continue;
            if (next[0] == 0x1e)
                return JsonSerializer.Deserialize<JsonElement>(bytes.ToArray());
            bytes.Add(next[0]);
        }
    }

    private static async Task<JsonElement> ReadType(WebSocket socket, int type, CancellationToken cancellationToken)
    {
        while (true)
        {
            var message = await Read(socket, cancellationToken);
            if (message.TryGetProperty("type", out var value) && value.GetInt32() == type)
                return message;
        }
    }

    private static async Task<JsonElement> Snapshot(WebSocket socket, CancellationToken cancellationToken)
    {
        await Write(socket, "{\"type\":1,\"invocationId\":\"1\",\"target\":\"Snapshot\",\"arguments\":[]}", cancellationToken);
        return (await ReadType(socket, 3, cancellationToken)).GetProperty("result");
    }

    private static async Task<JsonElement> ReadChange(WebSocket socket, CancellationToken cancellationToken) =>
        (await ReadType(socket, 1, cancellationToken)).GetProperty("arguments")[0];
}