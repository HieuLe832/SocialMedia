using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Notifications;

public sealed record NotificationResponse(Guid Id, string Type, UserSummaryResponse Actor, Guid? PostId,
    Guid? CommentId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

public sealed record NotificationPageResponse(IReadOnlyList<NotificationResponse> Items, string? NextCursor, int UnreadCount);
