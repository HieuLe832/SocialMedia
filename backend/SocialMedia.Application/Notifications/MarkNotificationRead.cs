namespace SocialMedia.Application.Notifications;

public interface INotificationStore
{
    Task<bool> TryMarkVisibleReadAsync(Guid viewerId, Guid id, DateTimeOffset now, CancellationToken cancellationToken);
}

public sealed class MarkNotificationRead(INotificationStore notifications, TimeProvider time)
{
    public async Task ExecuteAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        if (!await notifications.TryMarkVisibleReadAsync(viewerId, id, time.GetUtcNow(), cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "Notification not found.");
    }
}
