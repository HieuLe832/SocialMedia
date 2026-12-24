using SocialMedia.Application.Users;

namespace SocialMedia.Api.Features.Users;

internal static class ResponseMappings
{
    public static ProfileResponse ToResponse(this ProfileResult value) =>
        new(value.Id, value.Username, value.DisplayName, value.Bio, value.AvatarUrl, value.CreatedAt, value.FollowerCount, value.FollowingCount, value.IsFollowedByMe, value.PinnedPostId);

    public static UserSummaryResponse ToResponse(this UserSummary value) =>
        new(value.Id, value.Username, value.DisplayName, value.AvatarUrl);

    public static UserSuggestionResponse ToResponse(this UserSuggestionResult value) =>
        new(value.User.ToResponse(), value.MutualFollowCount, value.FollowerCount);

    public static AccountResponse ToResponse(this AccountResult value) =>
        new(value.Id, value.Username, value.Email, value.DisplayName, value.Bio, value.AvatarUrl, value.CreatedAt);

    public static PageResponse<TResponse> ToResponse<T, TResponse>(this PageResult<T> page, Func<T, TResponse> map) =>
        new(page.Items.Select(map).ToArray(), page.Page, page.PageSize, page.HasMore);
}
