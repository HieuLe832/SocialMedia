using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Posts;

namespace SocialMedia.Api.Features.Posts;

public sealed record WritePostRequest([Required, StringLength(PostCommands.MaxContentLength)] string Content, byte[]? Image = null);

public sealed record EditPostRequest([Required, StringLength(PostCommands.MaxContentLength)] string Content,
    byte[]? Image = null, bool RemoveImage = false);

public sealed record PostAuthorResponse(Guid Id, string Username, string DisplayName, string? AvatarUrl);

public sealed record PostResponse(
    Guid Id,
    PostAuthorResponse Author,
    string Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    int LikeCount,
    bool IsLikedByMe,
    int CommentCount,
    DateTimeOffset? BookmarkedAt,
    bool IsPinned,
    bool HasImage)
{
    public bool IsBookmarkedByMe => BookmarkedAt is not null;
}

public sealed record PostPageResponse(IReadOnlyList<PostResponse> Items, string? NextCursor);

public sealed record BookmarkResponse(PostResponse Post, DateTimeOffset SavedAt);

public sealed record BookmarkPageResponse(IReadOnlyList<BookmarkResponse> Items, string? NextCursor);

public sealed record PinPostRequest(Guid? PostId);
