using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Messages;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Messages;

public sealed record OpenConversationRequest(Guid UserId);

public sealed record SendMessageRequest([Required, StringLength(ConversationCommands.MaxContentLength)] string Content);

public sealed record ReadConversationRequest(Guid MessageId);

public sealed record MessageResponse(Guid Id, long Sequence, Guid ConversationId, Guid SenderId, string Content, DateTimeOffset CreatedAt);

public sealed record ConversationResponse(Guid Id, UserSummaryResponse OtherUser, DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt, MessageResponse? LastMessage, int UnreadCount);

public sealed record ConversationPageResponse(IReadOnlyList<ConversationResponse> Items, string? NextCursor);

public sealed record MessagePageResponse(IReadOnlyList<MessageResponse> Items, long? NextBefore);
