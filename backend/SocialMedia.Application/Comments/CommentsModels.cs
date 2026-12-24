using SocialMedia.Application.Users;

namespace SocialMedia.Application.Comments;

public sealed record CommentResult(Guid Id,
    Guid PostId,
    Guid? ParentCommentId,
    UserSummary Author,
    string? Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    bool IsDeleted,
    int ReplyCount);

public sealed record CommentPageResult(IReadOnlyList<CommentResult> Items, string? NextCursor);
