using SocialMedia.Application.Users;

namespace SocialMedia.Application.Comments;

public interface ICommentStore
{
    Task<CommentResult> CreateAsync(Guid viewerId, Guid postId, Guid commentId, string content, Guid? parentCommentId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<CommentPageResult> ListAsync(Guid viewerId, Guid postId, Guid? parentCommentId, string? cursor, int limit, CancellationToken cancellationToken);
    Task<CommentResult> UpdateAsync(Guid viewerId, Guid commentId, string content, DateTimeOffset now, CancellationToken cancellationToken);
    Task DeleteAsync(Guid viewerId, Guid commentId, DateTimeOffset now, CancellationToken cancellationToken);
}
