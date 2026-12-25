using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Tests.Unit;

public sealed class PresenceTrackerTests
{
    private readonly PresenceTracker tracker = new();
    private readonly Guid user = Guid.NewGuid();

    [Fact]
    public void Goes_offline_only_after_the_last_connection_is_confirmed_closed()
    {
        Assert.True(tracker.Connect(user, "a"));
        Assert.False(tracker.Connect(user, "b"));
        Assert.Null(tracker.Disconnect(user, "a"));

        var version = tracker.Disconnect(user, "b");

        Assert.NotNull(version);
        Assert.True(tracker.IsOnline(user));
        Assert.True(tracker.TryGoOffline(user, version.Value));
        Assert.False(tracker.IsOnline(user));
    }

    [Fact]
    public void Reconnecting_cancels_a_pending_offline()
    {
        tracker.Connect(user, "a");
        var version = tracker.Disconnect(user, "a")!.Value;

        Assert.False(tracker.Connect(user, "b"));
        Assert.False(tracker.TryGoOffline(user, version));
        Assert.True(tracker.IsOnline(user));
    }
}