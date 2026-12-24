using SocialMedia.Application.Notifications;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Notifications;

internal static class ResponseMappings
{
    public static NotificationResponse ToResponse(this NotificationResult value) =>
        new(value.Id, value.Type, value.Actor.ToResponse(), value.PostId, value.CommentId, value.CreatedAt, value.ReadAt);

    public static NotificationPageResponse ToResponse(this NotificationPageResult value) =>
        new(value.Items.Select(item => item.ToResponse()).ToArray(), value.NextCursor, value.UnreadCount);
}
