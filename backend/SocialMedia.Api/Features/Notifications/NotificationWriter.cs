using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;

namespace SocialMedia.Api.Features.Notifications;

public sealed class NotificationWriter(AppDbContext db, TimeProvider time)
{
    public void Add(NotificationType type, Guid recipientId, Guid actorId, Guid? postId = null, Guid? commentId = null)
    {
        if (recipientId == actorId)
            return;

        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = recipientId,
            ActorId = actorId,
            Type = type,
            PostId = postId,
            CommentId = commentId,
            CreatedAt = time.GetUtcNow()
        });
    }
}
