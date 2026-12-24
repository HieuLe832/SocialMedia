using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class NotificationVisibility(AppDbContext db, Visibility visibility)
{
    internal IQueryable<Notification> Visible(Guid viewerId)
    {
        var users = visibility.Users(viewerId).Select(user => user.Id);
        var posts = visibility.Posts(viewerId).Select(post => post.Id);
        var comments = visibility.Comments(viewerId).Where(comment => comment.DeletedAt == null).Select(comment => comment.Id);
        return db.Notifications.AsNoTracking().Where(notification => notification.RecipientId == viewerId && users.Contains(notification.ActorId)
            && (notification.PostId == null || posts.Contains(notification.PostId.Value))
            && (notification.CommentId == null || comments.Contains(notification.CommentId.Value)));
    }

}
