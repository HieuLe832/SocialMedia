using SocialMedia.Application.Posts;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Posts;

internal static class ResponseMappings
{
    public static PostAuthorResponse ToResponse(this PostAuthor value) =>
        new(value.Id, value.Username, value.DisplayName, value.AvatarUrl);

    public static PostResponse ToResponse(this PostResult value) =>
        new(value.Id, value.Author.ToResponse(), value.Content, value.CreatedAt, value.UpdatedAt, value.LikeCount, value.IsLikedByMe, value.CommentCount, value.BookmarkedAt, value.IsPinned, value.HasImage);

    public static PostPageResponse ToResponse(this PostPageResult value) =>
        new(value.Items.Select(item => item.ToResponse()).ToArray(), value.NextCursor);

    public static BookmarkResponse ToResponse(this BookmarkResult value) =>
        new(value.Post.ToResponse(), value.SavedAt);

    public static BookmarkPageResponse ToResponse(this BookmarkPageResult value) =>
        new(value.Items.Select(item => item.ToResponse()).ToArray(), value.NextCursor);
}
