namespace SocialMedia.Application.Notifications;

public interface INotificationSignal
{
    bool IsConnected(Guid recipientId);
    Task RefreshAsync(Guid recipientId, CancellationToken cancellationToken);
}
