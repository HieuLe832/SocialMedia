namespace SocialMedia.Application.Posts;

public sealed record PostAuthor(Guid Id, string Username, string DisplayName, string? AvatarUrl);

public sealed record PostResult(Guid Id,
    PostAuthor Author,
    string Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    int LikeCount,
    bool IsLikedByMe,
    int CommentCount,
    DateTimeOffset? BookmarkedAt,
    bool IsPinned,
    bool HasImage);

public sealed record PostImage(byte[] Data, string ContentType);

public sealed record PostPageResult(IReadOnlyList<PostResult> Items, string? NextCursor);

public sealed record BookmarkResult(PostResult Post, DateTimeOffset SavedAt);

public sealed record BookmarkPageResult(IReadOnlyList<BookmarkResult> Items, string? NextCursor);
