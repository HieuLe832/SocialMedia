using System.ComponentModel.DataAnnotations;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Messages;

public sealed record OpenConversationRequest(Guid UserId);

public sealed record SendMessageRequest([Required, StringLength(Message.MaxContentLength)] string Content);

public sealed record ReadConversationRequest(Guid MessageId);

public sealed record MessageResponse(Guid Id, long Sequence, Guid ConversationId, Guid SenderId, string Content, DateTimeOffset CreatedAt)
{
    public static MessageResponse From(Message message) => new(message.Id, message.Sequence, message.ConversationId,
        message.SenderId, message.Content, message.CreatedAt);
}

public sealed record ConversationResponse(Guid Id, UserSummaryResponse OtherUser, DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt, MessageResponse? LastMessage, int UnreadCount);

public sealed record ConversationPageResponse(IReadOnlyList<ConversationResponse> Items, string? NextCursor);

public sealed record MessagePageResponse(IReadOnlyList<MessageResponse> Items, long? NextBefore);
