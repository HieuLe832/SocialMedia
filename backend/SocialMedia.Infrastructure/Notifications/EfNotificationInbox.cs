using SocialMedia.Application;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Application.Notifications;
using SocialMedia.Application.Users;
using SocialMedia.Api.Data;
using SocialMedia.Infrastructure.Persistence;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class EfNotificationInbox(AppDbContext db, NotificationVisibility visibility) : INotificationInbox
{
    public async Task<NotificationPageResult> ListAsync(Guid viewerId, bool unreadOnly, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfNotificationInbox.ListAsync");
        var visible = visibility.Visible(viewerId);
        var unreadCount = await visible.CountAsync(notification => notification.ReadAt == null, cancellationToken);
        if (unreadOnly)
            visible = visible.Where(notification => notification.ReadAt == null);
        if (TimelineCursor.Decode(cursor) is { } point)
            visible = visible.Where(notification => EF.Functions.LessThan(ValueTuple.Create(notification.CreatedAt, notification.Id), ValueTuple.Create(point.CreatedAt, point.Id)));

        var items = await visible.OrderByDescending(notification => notification.CreatedAt).ThenByDescending(notification => notification.Id)
            .Take(limit + 1).Select(notification => new NotificationResult(notification.Id, notification.Type.ToString(),
                new UserSummary(notification.ActorId, notification.Actor.UserName!, notification.Actor.DisplayName, notification.Actor.AvatarUrl),
                notification.PostId, notification.CommentId, notification.CreatedAt, notification.ReadAt)).ToListAsync(cancellationToken);
        var hasMore = items.Count > limit;
        if (hasMore)
            items.RemoveAt(limit);
        return new NotificationPageResult(items, hasMore ? TimelineCursor.Encode(new TimelinePosition(items[^1].CreatedAt, items[^1].Id)) : null, unreadCount);
    }

    public async Task MarkAllReadAsync(Guid viewerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfNotificationInbox.MarkAllReadAsync");
        await visibility.Visible(viewerId).Where(notification => notification.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.ReadAt, now), cancellationToken);
    }

    public async Task<bool> TryDeleteAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfNotificationInbox.TryDeleteAsync");
        var deleted = await db.Notifications.Where(notification => notification.RecipientId == viewerId && notification.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted != 0;
    }
}
