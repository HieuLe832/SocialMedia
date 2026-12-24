using SocialMedia.Application.Users;

namespace SocialMedia.Application.SocialGraph;

public interface IFollowStore
{
    Task FollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken);
    Task UnfollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken);
    Task<PageResult<UserSummary>> FollowersAsync(Guid viewerId, Guid targetId, int page, int pageSize, CancellationToken cancellationToken);
    Task<PageResult<UserSummary>> FollowingAsync(Guid viewerId, Guid targetId, int page, int pageSize, CancellationToken cancellationToken);
}
