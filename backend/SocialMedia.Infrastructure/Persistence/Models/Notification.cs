using SocialMedia.Domain.Notifications;

namespace SocialMedia.Api.Domain;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientId { get; set; }
    public AppUser Recipient { get; set; } = null!;
    public Guid ActorId { get; set; }
    public AppUser Actor { get; set; } = null!;
    public NotificationType Type { get; set; }
    public Guid? PostId { get; set; }
    public Post? Post { get; set; }
    public Guid? CommentId { get; set; }
    public Comment? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public bool PendingDelivery { get; set; }
    public Guid? DeliveryLeaseId { get; set; }
    public DateTimeOffset? DeliveryLeaseUntil { get; set; }
}
