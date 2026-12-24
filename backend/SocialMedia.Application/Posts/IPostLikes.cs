using SocialMedia.Application.Users;

namespace SocialMedia.Application.Posts;

public interface IPostLikes
{
    Task LikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task UnlikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task<PageResult<UserSummary>> LikesAsync(Guid viewerId, Guid postId, int page, int pageSize, CancellationToken cancellationToken);
}
