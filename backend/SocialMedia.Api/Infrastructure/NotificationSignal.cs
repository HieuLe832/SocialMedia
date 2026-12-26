using Microsoft.AspNetCore.SignalR;
using SocialMedia.Application.Notifications;

namespace SocialMedia.Api.Infrastructure;

internal sealed class NotificationSignal(PresenceTracker tracker, IHubContext<PresenceHub> hub) : INotificationSignal
{
    public bool IsConnected(Guid recipientId) => tracker.IsOnline(recipientId);

    public Task RefreshAsync(Guid recipientId, CancellationToken cancellationToken) =>
        hub.Clients.User(recipientId.ToString()).SendAsync("NotificationsChanged", cancellationToken);
}
