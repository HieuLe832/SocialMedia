using SocialMedia.Domain.Content;

namespace SocialMedia.Api.Domain;

public sealed class Post
{
    public const int MaxContentLength = ContentRules.PostLimit;

    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public AppUser Author { get; set; } = null!;
    public string Content { get; set; } = string.Empty;
    public byte[]? ImageData { get; set; }
    public string? ImageContentType { get; set; }
    public bool IsHidden { get; set; }
    public bool IsPinned { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public ICollection<PostLike> Likes { get; set; } = [];
    public ICollection<Comment> Comments { get; set; } = [];
    public ICollection<Bookmark> Bookmarks { get; set; } = [];
}
