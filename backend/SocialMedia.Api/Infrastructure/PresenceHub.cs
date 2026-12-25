using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SocialMedia.Application.Users;

namespace SocialMedia.Api.Infrastructure;

public sealed record PresenceStatus(Guid UserId, bool Online, DateTimeOffset? LastSeenAt);

// Tokens keep the raw "sub" claim, which SignalR does not use by default.
public sealed class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
}

[Authorize]
public sealed class PresenceHub(
    PresenceTracker tracker,
    IPresenceStore store,
    TimeProvider time,
    IConfiguration configuration,
    IHostApplicationLifetime lifetime) : Hub
{
    public const string Path = "/api/presence";

    private Guid UserId => Guid.Parse(Context.UserIdentifier!);

    public override async Task OnConnectedAsync()
    {
        var userId = UserId;
        if (!tracker.Connect(userId, Context.ConnectionId))
            return;
        try
        {
            var peers = await store.VisiblePeersAsync(userId, Context.ConnectionAborted);
            await Publish(peers, new PresenceStatus(userId, true, null));
        }
        catch
        {
            // SignalR skips OnDisconnectedAsync when OnConnectedAsync fails.
            if (tracker.Disconnect(userId, Context.ConnectionId) is { } version)
                tracker.TryGoOffline(userId, version);
            throw;
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        if (tracker.Disconnect(userId, Context.ConnectionId) is not { } version)
            return;
        var lastSeenAt = time.GetUtcNow();
        var grace = TimeSpan.FromSeconds(configuration.GetValue("Presence:GraceSeconds", 10));
        try
        {
            await Task.Delay(grace, time, lifetime.ApplicationStopping);
        }
        catch (OperationCanceledException)
        {
            // Shutting down: save without waiting.
        }
        if (!tracker.TryGoOffline(userId, version))
            return;
        await store.SaveLastSeenAsync(userId, lastSeenAt, CancellationToken.None);
        var peers = await store.VisiblePeersAsync(userId, CancellationToken.None);
        await Publish(peers, new PresenceStatus(userId, false, lastSeenAt));
    }

    public async Task<IReadOnlyList<PresenceStatus>> Snapshot()
    {
        var peers = await store.VisiblePeersAsync(UserId, Context.ConnectionAborted);
        return peers.Select(peer =>
        {
            var online = tracker.IsOnline(peer.UserId);
            return new PresenceStatus(peer.UserId, online, online ? null : peer.LastSeenAt);
        }).ToArray();
    }

    private Task Publish(IReadOnlyList<PresencePeer> peers, PresenceStatus status) =>
        Clients.Users(peers.Select(peer => peer.UserId.ToString()).ToArray())
            .SendAsync("PresenceChanged", status);
}