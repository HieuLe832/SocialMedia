using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Notifications;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Posts;

public sealed class PostService(AppDbContext db, TimeProvider time, Visibility visibility, NotificationWriter notifications)
{
    public async Task<PostResponse> CreateAsync(Guid authorId, WritePostRequest request, CancellationToken cancellationToken)
    {
        var post = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = authorId,
            Content = ValidateContent(request.Content),
            CreatedAt = time.GetUtcNow()
        };
        db.Posts.Add(post);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(authorId, post.Id, cancellationToken);
    }

    public async Task<PostResponse> GetAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken) =>
        await Project(visibility.Posts(viewerId).Where(post => post.Id == postId), viewerId).SingleOrDefaultAsync(cancellationToken)
        ?? throw new ApiException(404, "Post not found.");

    public async Task<PostResponse> UpdateAsync(Guid viewerId, Guid postId, WritePostRequest request, CancellationToken cancellationToken)
    {
        var content = ValidateContent(request.Content);
        var now = time.GetUtcNow();
        var changed = await visibility.Posts(viewerId).Where(post => post.Id == postId && post.AuthorId == viewerId)
            .ExecuteUpdateAsync(update => update.SetProperty(post => post.Content, content)
                .SetProperty(post => post.UpdatedAt, now), cancellationToken);
        if (changed == 0)
            await ThrowWriteFailureAsync(viewerId, postId, cancellationToken);

        return await GetAsync(viewerId, postId, cancellationToken);
    }

    public async Task DeleteAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        var deleted = await visibility.Posts(viewerId).Where(post => post.Id == postId && post.AuthorId == viewerId)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
            await ThrowWriteFailureAsync(viewerId, postId, cancellationToken);
    }

    public Task<PostPageResponse> FeedAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        var posts = visibility.Posts(viewerId).Where(post => post.AuthorId == viewerId ||
            db.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == post.AuthorId));
        return ReadPageAsync(posts, viewerId, cursor, limit, cancellationToken);
    }

    public async Task<PostPageResponse> UserPostsAsync(Guid viewerId, Guid authorId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        await visibility.EnsureUserAsync(viewerId, authorId, cancellationToken);
        return await ReadPageAsync(visibility.Posts(viewerId).Where(post => post.AuthorId == authorId), viewerId, cursor, limit, cancellationToken);
    }

    public Task<PostPageResponse> SearchAsync(Guid viewerId, string query, string? cursor, int limit, CancellationToken cancellationToken)
    {
        var term = query.Trim().ToLowerInvariant();
        if (term.Length == 0 || term.Contains('\0'))
            throw new ApiException(400, "Enter a search query.");
        return ReadPageAsync(visibility.Posts(viewerId).Where(post => post.Content.ToLower().Contains(term)), viewerId, cursor, limit, cancellationToken);
    }

    public async Task PinAsync(Guid viewerId, Guid? postId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Serialize changes to the one pinned post for this account.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Users\" WHERE \"Id\" = {viewerId} FOR UPDATE", cancellationToken);
        await db.Posts.Where(post => post.AuthorId == viewerId && post.IsPinned)
            .ExecuteUpdateAsync(update => update.SetProperty(post => post.IsPinned, false), cancellationToken);
        if (postId is { } id)
        {
            var changed = await visibility.Posts(viewerId).Where(post => post.Id == id && post.AuthorId == viewerId)
                .ExecuteUpdateAsync(update => update.SetProperty(post => post.IsPinned, true), cancellationToken);
            if (changed == 0)
                await ThrowWriteFailureAsync(viewerId, id, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task LikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        var authorId = await visibility.Posts(viewerId).Where(post => post.Id == postId)
            .Select(post => (Guid?)post.AuthorId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new ApiException(404, "Post not found.");
        var now = time.GetUtcNow();

        // PostgreSQL enforces the composite key even when requests arrive simultaneously.
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "PostLikes" ("PostId", "UserId", "CreatedAt")
                VALUES ({postId}, {viewerId}, {now})
                ON CONFLICT ("PostId", "UserId") DO NOTHING
                """, cancellationToken);
            if (inserted != 0)
            {
                notifications.Add(NotificationType.PostLike, authorId, viewerId, postId);
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ApiException(404, "Post no longer exists.");
        }
    }

    public async Task UnlikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        await db.PostLikes.Where(like => like.PostId == postId && like.UserId == viewerId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<PageResponse<UserSummaryResponse>> LikesAsync(Guid viewerId, Guid postId, int page, int pageSize, CancellationToken cancellationToken)
    {
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        var visibleUsers = visibility.Users(viewerId).Select(user => user.Id);
        var likes = await db.PostLikes.AsNoTracking()
            .Where(like => like.PostId == postId && visibleUsers.Contains(like.UserId))
            .OrderByDescending(like => like.CreatedAt).ThenBy(like => like.UserId)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(like => new UserSummaryResponse(like.UserId, like.User.UserName!, like.User.DisplayName, like.User.AvatarUrl))
            .ToListAsync(cancellationToken);
        return new PageResponse<UserSummaryResponse>(likes.Take(pageSize).ToArray(), page, pageSize, likes.Count > pageSize);
    }

    public async Task BookmarkAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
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
            throw new ApiException(404, "Post no longer exists.");
        }
    }

    public async Task RemoveBookmarkAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken) =>
        await db.Bookmarks.Where(bookmark => bookmark.UserId == viewerId && bookmark.PostId == postId)
            .ExecuteDeleteAsync(cancellationToken);

    public async Task<BookmarkPageResponse> BookmarksAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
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
        var posts = await Project(orderedPosts, viewerId).Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = posts.Count > limit;
        if (hasMore)
            posts.RemoveAt(limit);
        var entries = posts.Select(post => new BookmarkResponse(post, post.BookmarkedAt!.Value)).ToArray();
        var next = hasMore ? new TimelineCursor(entries[^1].SavedAt, entries[^1].Post.Id).Encode() : null;
        return new BookmarkPageResponse(entries, next);
    }

    private async Task<PostPageResponse> ReadPageAsync(IQueryable<Post> posts, Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        if (TimelineCursor.Decode(cursor) is { } point)
        {
            posts = posts.Where(post => EF.Functions.LessThan(
                ValueTuple.Create(post.CreatedAt, post.Id), ValueTuple.Create(point.CreatedAt, point.Id)));
        }

        var ordered = posts.OrderByDescending(post => post.CreatedAt).ThenByDescending(post => post.Id);
        var items = await Project(ordered, viewerId).Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = items.Count > limit;
        if (hasMore)
            items.RemoveAt(limit);

        var next = hasMore ? new TimelineCursor(items[^1].CreatedAt, items[^1].Id).Encode() : null;
        return new PostPageResponse(items, next);
    }

    private IQueryable<PostResponse> Project(IQueryable<Post> posts, Guid viewerId)
    {
        var users = visibility.Users(viewerId).Select(user => user.Id);
        var comments = visibility.Comments(viewerId).Where(comment => comment.DeletedAt == null);
        return posts.Select(post => new PostResponse(
            post.Id,
            new PostAuthorResponse(post.AuthorId, post.Author.UserName!, post.Author.DisplayName, post.Author.AvatarUrl),
            post.Content,
            post.CreatedAt,
            post.UpdatedAt,
            post.Likes.Count(like => users.Contains(like.UserId)),
            post.Likes.Any(like => like.UserId == viewerId),
            comments.Count(comment => comment.PostId == post.Id),
            post.Bookmarks.Where(bookmark => bookmark.UserId == viewerId).Select(bookmark => (DateTimeOffset?)bookmark.CreatedAt).FirstOrDefault(),
            post.IsPinned));
    }

    private async Task ThrowWriteFailureAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        throw new ApiException(403, "Only the author can change this post.");
    }

    private static string ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > Post.MaxContentLength || content.Contains('\0'))
            throw new ApiException(400, $"Post content must contain 1–{Post.MaxContentLength} characters and no null characters.");

        return content.Trim();
    }
}
