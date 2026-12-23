using System.ComponentModel.DataAnnotations;
using SocialMedia.Api.Domain;

namespace SocialMedia.Api.Features.Posts;

public sealed record WritePostRequest([Required, StringLength(Post.MaxContentLength)] string Content);

public sealed record PostAuthorResponse(Guid Id, string Username, string DisplayName, string? AvatarUrl);

public sealed record PostResponse(
    Guid Id,
    PostAuthorResponse Author,
    string Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    int LikeCount,
    bool IsLikedByMe);

public sealed record PostPageResponse(IReadOnlyList<PostResponse> Items, string? NextCursor);
