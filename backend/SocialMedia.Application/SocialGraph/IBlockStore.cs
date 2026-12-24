using SocialMedia.Application.Users;

namespace SocialMedia.Application.SocialGraph;

public interface IBlockStore
{
    Task BlockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken);
    Task UnblockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken);
    Task<PageResult<UserSummary>> ListAsync(Guid viewerId, int page, int pageSize, CancellationToken cancellationToken);
}
