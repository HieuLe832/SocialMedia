using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Posts;
using Npgsql;

namespace SocialMedia.Infrastructure.Posts;

internal sealed class EfPostBookmarks(AppDbContext db, Visibility visibility, TimeProvider time, EfPostQueries queries) : IPostBookmarks
{
    public async Task BookmarkAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostBookmarks.BookmarkAsync");
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        var now = time.GetUtcNow();
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Bookmarks" ("PostId", "UserId", "CreatedAt")
                VALUES ({postId}, {viewerId}, {now})
                ON CONFLICT ("PostId", "UserId") DO NOTHING
                """, cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new UseCaseException(ErrorKind.NotFound, "Post no longer exists.");
        }
    }

    public async Task RemoveBookmarkAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostBookmarks.RemoveBookmarkAsync");
        await db.Bookmarks.Where(bookmark => bookmark.UserId == viewerId && bookmark.PostId == postId)
                .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<BookmarkPageResult> BookmarksAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostBookmarks.BookmarksAsync");
        var bookmarks = db.Bookmarks.AsNoTracking().Where(bookmark => bookmark.UserId == viewerId);
        if (TimelineCursor.Decode(cursor) is { } point)
        {
            bookmarks = bookmarks.Where(bookmark => EF.Functions.LessThan(
                ValueTuple.Create(bookmark.CreatedAt, bookmark.PostId), ValueTuple.Create(point.CreatedAt, point.Id)));
        }

        var orderedPosts = bookmarks.Join(visibility.Posts(viewerId),
                bookmark => bookmark.PostId, post => post.Id, (bookmark, post) => new { bookmark, post })
            .OrderByDescending(item => item.bookmark.CreatedAt).ThenByDescending(item => item.bookmark.PostId)
            .Select(item => item.post);
        var posts = await queries.Project(orderedPosts, viewerId).Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = posts.Count > limit;
        if (hasMore)
            posts.RemoveAt(limit);
        var entries = posts.Select(post => new BookmarkResult(post, post.BookmarkedAt!.Value)).ToArray();
        var next = hasMore ? TimelineCursor.Encode(new TimelinePosition(entries[^1].SavedAt, entries[^1].Post.Id)) : null;
        return new BookmarkPageResult(entries, next);
    }
}
