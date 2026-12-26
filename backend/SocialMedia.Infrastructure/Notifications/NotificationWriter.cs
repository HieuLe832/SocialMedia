using SocialMedia.Api.Data;
using SocialMedia.Domain.Notifications;
using SocialMedia.Api.Domain;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class NotificationWriter(AppDbContext db, TimeProvider time, NotificationDelivery delivery)
{
    public void Add(NotificationDraft? draft)
    {
        if (draft is null)
            return;

        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = draft.RecipientId,
            PendingDelivery = delivery.Enabled,
            ActorId = draft.ActorId,
            Type = draft.Type,
            PostId = draft.PostId,
            CommentId = draft.CommentId,
            CreatedAt = time.GetUtcNow()
        });
    }
}
