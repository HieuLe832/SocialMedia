using Microsoft.EntityFrameworkCore;
using SocialMedia.Application.Notifications;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class EfNotificationStore(NotificationVisibility visibility) : INotificationStore
{
    public async Task<bool> TryMarkVisibleReadAsync(Guid viewerId, Guid id, DateTimeOffset now, CancellationToken cancellationToken) =>
        await visibility.Visible(viewerId).Where(notification => notification.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.ReadAt, notification => notification.ReadAt ?? now), cancellationToken) != 0;
}
