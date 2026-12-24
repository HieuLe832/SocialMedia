namespace SocialMedia.Application.Users;

public interface IProfileQueries
{
    Task<ProfileResult> GetProfileAsync(Guid viewerId, Guid id, CancellationToken cancellationToken);
    Task<PageResult<ProfileResult>> SearchAsync(Guid viewerId, string query, int page, int pageSize, CancellationToken cancellationToken);
    Task<PageResult<UserSuggestionResult>> SuggestionsAsync(Guid viewerId, int page, int pageSize, CancellationToken cancellationToken);
}
