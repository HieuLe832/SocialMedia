using SocialMedia.Application.Users;

namespace SocialMedia.Application.Posts;

public interface IPostQueries
{
    Task<PostResult> GetAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task<PostImage> GetImageAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task<PostPageResult> FeedAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken);
    Task<PostPageResult> UserPostsAsync(Guid viewerId, Guid authorId, string? cursor, int limit, CancellationToken cancellationToken);
    Task<PostPageResult> SearchAsync(Guid viewerId, string query, string? cursor, int limit, CancellationToken cancellationToken);
}
