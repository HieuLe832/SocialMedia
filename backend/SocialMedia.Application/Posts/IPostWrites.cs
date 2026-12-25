using SocialMedia.Application.Users;

namespace SocialMedia.Application.Posts;

public interface IPostWrites
{
    Task CreateAsync(Guid authorId, Guid postId, string content, PostImage? image, DateTimeOffset now, CancellationToken cancellationToken);
    Task UpdateAsync(Guid viewerId, Guid postId, string content, PostImage? image, bool removeImage, DateTimeOffset now, CancellationToken cancellationToken);
    Task DeleteAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task PinAsync(Guid viewerId, Guid? postId, CancellationToken cancellationToken);
}
