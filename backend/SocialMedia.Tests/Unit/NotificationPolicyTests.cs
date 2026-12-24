using SocialMedia.Domain.Notifications;

namespace SocialMedia.Tests.Unit;

public sealed class NotificationPolicyTests
{
    [Fact]
    public void Notifications_are_directed_to_only_the_affected_user()
    {
        var actor = Guid.NewGuid();
        var author = Guid.NewGuid();
        var parentAuthor = Guid.NewGuid();
        var post = Guid.NewGuid();
        var comment = Guid.NewGuid();
        Assert.Equal(new NotificationDraft(NotificationType.Follow, author, actor, null, null), NotificationPolicy.Follow(author, actor));
        Assert.Equal(new NotificationDraft(NotificationType.PostLike, author, actor, post, null), NotificationPolicy.Like(author, actor, post));
        Assert.Equal(new NotificationDraft(NotificationType.Comment, author, actor, post, comment), NotificationPolicy.Comment(author, null, actor, post, comment));
        Assert.Equal(new NotificationDraft(NotificationType.Reply, parentAuthor, actor, post, comment), NotificationPolicy.Comment(author, parentAuthor, actor, post, comment));
        Assert.Null(NotificationPolicy.Follow(actor, actor));
        Assert.Null(NotificationPolicy.Like(actor, actor, post));
        Assert.Null(NotificationPolicy.Comment(actor, null, actor, post, comment));
        Assert.Null(NotificationPolicy.Comment(author, actor, actor, post, comment));
    }
}
