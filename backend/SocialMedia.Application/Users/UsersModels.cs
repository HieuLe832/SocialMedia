namespace SocialMedia.Application.Users;

public sealed record ProfileResult(Guid Id,
    string Username,
    string DisplayName,
    string Bio,
    string? AvatarUrl,
    DateTimeOffset CreatedAt,
    int FollowerCount,
    int FollowingCount,
    bool IsFollowedByMe,
    Guid? PinnedPostId);

public sealed record UserSummary(Guid Id, string Username, string DisplayName, string? AvatarUrl);

public sealed record UserSuggestionResult(UserSummary User, int MutualFollowCount, int FollowerCount);

public sealed record AccountResult(Guid Id,
    string Username,
    string Email,
    string DisplayName,
    string Bio,
    string? AvatarUrl,
    DateTimeOffset CreatedAt);

public sealed record UpdateProfileInput(string? DisplayName, string? Bio);

public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, bool HasMore);
