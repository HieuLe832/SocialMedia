using SocialMedia.Application.Users;

namespace SocialMedia.Application.Posts;

public interface IPostBookmarks
{
    Task BookmarkAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task RemoveBookmarkAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken);
    Task<BookmarkPageResult> BookmarksAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken);
}
