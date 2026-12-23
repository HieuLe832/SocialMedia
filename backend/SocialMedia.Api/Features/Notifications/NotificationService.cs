using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Notifications;

public sealed class NotificationService(AppDbContext db, Visibility visibility, TimeProvider time)
{
    private IQueryable<Notification> Visible(Guid viewerId)
    {
        var users = visibility.Users(viewerId).Select(user => user.Id);
        var posts = visibility.Posts(viewerId).Select(post => post.Id);
        var comments = visibility.Comments(viewerId).Where(comment => comment.DeletedAt == null).Select(comment => comment.Id);
        return db.Notifications.AsNoTracking().Where(notification => notification.RecipientId == viewerId && users.Contains(notification.ActorId)
            && (notification.PostId == null || posts.Contains(notification.PostId.Value))
            && (notification.CommentId == null || comments.Contains(notification.CommentId.Value)));
    }

    public async Task<NotificationPageResponse> ListAsync(Guid viewerId, bool unreadOnly, string? cursor, int limit, CancellationToken cancellationToken)
    {
        var visible = Visible(viewerId);
        var unreadCount = await visible.CountAsync(notification => notification.ReadAt == null, cancellationToken);
        if (unreadOnly)
            visible = visible.Where(notification => notification.ReadAt == null);
        if (TimelineCursor.Decode(cursor) is { } point)
            visible = visible.Where(notification => EF.Functions.LessThan(ValueTuple.Create(notification.CreatedAt, notification.Id), ValueTuple.Create(point.CreatedAt, point.Id)));

        var items = await visible.OrderByDescending(notification => notification.CreatedAt).ThenByDescending(notification => notification.Id)
            .Take(limit + 1).Select(notification => new NotificationResponse(notification.Id, notification.Type.ToString(),
                new UserSummaryResponse(notification.ActorId, notification.Actor.UserName!, notification.Actor.DisplayName, notification.Actor.AvatarUrl),
                notification.PostId, notification.CommentId, notification.CreatedAt, notification.ReadAt)).ToListAsync(cancellationToken);
        var hasMore = items.Count > limit;
        if (hasMore)
            items.RemoveAt(limit);
        return new NotificationPageResponse(items, hasMore ? new TimelineCursor(items[^1].CreatedAt, items[^1].Id).Encode() : null, unreadCount);
    }

    public async Task MarkReadAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var changed = await Visible(viewerId).Where(notification => notification.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.ReadAt, notification => notification.ReadAt ?? now), cancellationToken);
        if (changed == 0)
            throw new ApiException(404, "Notification not found.");
    }

    public async Task MarkAllReadAsync(Guid viewerId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await Visible(viewerId).Where(notification => notification.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.ReadAt, now), cancellationToken);
    }

    public async Task DeleteAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        var deleted = await db.Notifications.Where(notification => notification.RecipientId == viewerId && notification.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
            throw new ApiException(404, "Notification not found.");
    }
}
