using SocialMedia.Application.Messages;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Messages;

internal static class ResponseMappings
{
    public static MessageResponse ToResponse(this MessageResult value) =>
        new(value.Id, value.Sequence, value.ConversationId, value.SenderId, value.Content, value.CreatedAt);

    public static ConversationResponse ToResponse(this ConversationResult value) =>
        new(value.Id, value.OtherUser.ToResponse(), value.CreatedAt, value.LastActivityAt, value.LastMessage?.ToResponse(), value.UnreadCount);

    public static ConversationPageResponse ToResponse(this ConversationPageResult value) =>
        new(value.Items.Select(item => item.ToResponse()).ToArray(), value.NextCursor);

    public static MessagePageResponse ToResponse(this MessagePageResult value) =>
        new(value.Items.Select(item => item.ToResponse()).ToArray(), value.NextBefore);
}
