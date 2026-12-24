namespace SocialMedia.Application.Notifications;

public interface INotificationInbox
{
    Task<NotificationPageResult> ListAsync(Guid viewerId, bool unreadOnly, string? cursor, int limit, CancellationToken cancellationToken);
    Task MarkAllReadAsync(Guid viewerId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<bool> TryDeleteAsync(Guid viewerId, Guid id, CancellationToken cancellationToken);
}

public sealed class NotificationCommands(INotificationInbox inbox, TimeProvider time)
{
    public Task MarkAllReadAsync(Guid viewerId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("NotificationCommands.MarkAllReadAsync");
        return inbox.MarkAllReadAsync(viewerId, time.GetUtcNow(), cancellationToken);
    }

    public async Task DeleteAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("NotificationCommands.DeleteAsync");
        if (!await inbox.TryDeleteAsync(viewerId, id, cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "Notification not found.");
    }
}
