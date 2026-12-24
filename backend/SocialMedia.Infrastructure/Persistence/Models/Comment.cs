using SocialMedia.Domain.Content;

namespace SocialMedia.Api.Domain;

public sealed class Comment
{
    public const int MaxContentLength = ContentRules.CommentLimit;

    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public Post Post { get; set; } = null!;
    public Guid AuthorId { get; set; }
    public AppUser Author { get; set; } = null!;
    public Guid? ParentCommentId { get; set; }
    public Comment? Parent { get; set; }
    public ICollection<Comment> Replies { get; set; } = [];
    public string Content { get; set; } = string.Empty;
    public bool IsHidden { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
