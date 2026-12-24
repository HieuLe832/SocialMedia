using SocialMedia.Application;
using SocialMedia.Application.Notifications;

namespace SocialMedia.Tests.Unit;

public sealed class MarkNotificationReadTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Uses_viewer_id_notification_id_and_clock(bool found)
    {
        var viewer = Guid.NewGuid();
        var id = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);
        using var source = new CancellationTokenSource();
        var store = new Store(found);
        var useCase = new MarkNotificationRead(store, new Clock(now));
        if (found)
            await useCase.ExecuteAsync(viewer, id, source.Token);
        else
        {
            var error = await Assert.ThrowsAsync<UseCaseException>(() => useCase.ExecuteAsync(viewer, id, source.Token));
            Assert.Equal(ErrorKind.NotFound, error.Kind);
            Assert.Equal("Notification not found.", error.Message);
        }
        Assert.Equal((viewer, id, now, source.Token), store.Call);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class Store(bool found) : INotificationStore
    {
        public (Guid, Guid, DateTimeOffset, CancellationToken) Call { get; private set; }
        public Task<bool> TryMarkVisibleReadAsync(Guid viewerId, Guid id, DateTimeOffset now, CancellationToken cancellationToken)
        {
            Call = (viewerId, id, now, cancellationToken);
            return Task.FromResult(found);
        }
    }
}
