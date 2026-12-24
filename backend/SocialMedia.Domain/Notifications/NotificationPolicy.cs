namespace SocialMedia.Domain.Notifications;

public enum NotificationType { Follow, PostLike, Comment, Reply }

public sealed record NotificationDraft(NotificationType Type, Guid RecipientId, Guid ActorId, Guid? PostId, Guid? CommentId);

public static class NotificationPolicy
{
    public static NotificationDraft? Follow(Guid target, Guid actor)
    {
        using var layerActivity = LayerActivity.Start("NotificationPolicy.Follow");
        return Create(NotificationType.Follow, target, actor, null, null);
    }
    public static NotificationDraft? Like(Guid author, Guid actor, Guid post)
    {
        using var layerActivity = LayerActivity.Start("NotificationPolicy.Like");
        return Create(NotificationType.PostLike, author, actor, post, null);
    }
    public static NotificationDraft? Comment(Guid postAuthor, Guid? parentAuthor, Guid actor, Guid post, Guid comment)
    {
        using var layerActivity = LayerActivity.Start("NotificationPolicy.Comment");
        return Create(parentAuthor.HasValue ? NotificationType.Reply : NotificationType.Comment, parentAuthor ?? postAuthor, actor, post, comment);
    }

    private static NotificationDraft? Create(NotificationType type, Guid recipient, Guid actor, Guid? post, Guid? comment) =>
        recipient == actor ? null : new(type, recipient, actor, post, comment);
}
