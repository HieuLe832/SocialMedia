using System.ComponentModel.DataAnnotations;
using SocialMedia.Api.Domain;

namespace SocialMedia.Api.Features.Users;

public sealed record ProfileResponse(Guid Id, string Username, string DisplayName, string Bio, string? AvatarUrl,
    DateTimeOffset CreatedAt, int FollowerCount, int FollowingCount, bool IsFollowedByMe, Guid? PinnedPostId);

public sealed record UserSummaryResponse(Guid Id, string Username, string DisplayName, string? AvatarUrl);

public sealed record UserSuggestionResponse(UserSummaryResponse User, int MutualFollowCount, int FollowerCount);

public sealed record AccountResponse(Guid Id, string Username, string Email, string DisplayName, string Bio, string? AvatarUrl, DateTimeOffset CreatedAt)
{
    public static AccountResponse From(AppUser user) =>
        new(user.Id, user.UserName!, user.Email!, user.DisplayName, user.Bio, user.AvatarUrl, user.CreatedAt);
}

public sealed record UpdateProfileRequest(
    [StringLength(80, MinimumLength = 1)] string? DisplayName,
    [StringLength(500)] string? Bio);

public sealed record PageResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, bool HasMore);
