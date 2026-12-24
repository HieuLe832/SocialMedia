using SocialMedia.Application.Comments;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Comments;

internal static class ResponseMappings
{
    public static CommentResponse ToResponse(this CommentResult value) =>
        new(value.Id, value.PostId, value.ParentCommentId, value.Author.ToResponse(), value.Content, value.CreatedAt, value.UpdatedAt, value.IsDeleted, value.ReplyCount);

    public static CommentPageResponse ToResponse(this CommentPageResult value) =>
        new(value.Items.Select(item => item.ToResponse()).ToArray(), value.NextCursor);
}
