using SocialMedia.Application.Users;

namespace SocialMedia.Application.Messages;

public sealed record MessageResult(Guid Id,
    long Sequence,
    Guid ConversationId,
    Guid SenderId,
    string Content,
    DateTimeOffset CreatedAt);

public sealed record ConversationResult(Guid Id,
    UserSummary OtherUser,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    MessageResult? LastMessage,
    int UnreadCount);

public sealed record ConversationPageResult(IReadOnlyList<ConversationResult> Items, string? NextCursor);

public sealed record MessagePageResult(IReadOnlyList<MessageResult> Items, long? NextBefore);
