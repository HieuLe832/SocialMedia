using SocialMedia.Application.Users;

namespace SocialMedia.Application.Notifications;

public sealed record NotificationResult(Guid Id,
    string Type,
    UserSummary Actor,
    Guid? PostId,
    Guid? CommentId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);

public sealed record NotificationPageResult(IReadOnlyList<NotificationResult> Items, string? NextCursor, int UnreadCount);
