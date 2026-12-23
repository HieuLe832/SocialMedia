using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Posts;

public sealed class PostService(AppDbContext db, TimeProvider time)
{
    private IQueryable<Post> VisiblePosts => db.Posts.AsNoTracking()
        .Where(post => !post.IsHidden && post.Author.IsActive);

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
        await Project(VisiblePosts.Where(post => post.Id == postId), viewerId).SingleOrDefaultAsync(cancellationToken)
        ?? throw new ApiException(404, "Post not found.");

    public async Task<PostResponse> UpdateAsync(Guid viewerId, Guid postId, WritePostRequest request, CancellationToken cancellationToken)
    {
        var content = ValidateContent(request.Content);
        var now = time.GetUtcNow();
        var changed = await VisiblePosts.Where(post => post.Id == postId && post.AuthorId == viewerId)
            .ExecuteUpdateAsync(update => update.SetProperty(post => post.Content, content)
                .SetProperty(post => post.UpdatedAt, now), cancellationToken);
        if (changed == 0)
            await ThrowWriteFailureAsync(postId, cancellationToken);

        return await GetAsync(viewerId, postId, cancellationToken);
    }

    public async Task DeleteAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        var deleted = await VisiblePosts.Where(post => post.Id == postId && post.AuthorId == viewerId)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
            await ThrowWriteFailureAsync(postId, cancellationToken);
    }

    public Task<PostPageResponse> FeedAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        var posts = VisiblePosts.Where(post => post.AuthorId == viewerId ||
            db.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == post.AuthorId));
        return ReadPageAsync(posts, viewerId, cursor, limit, cancellationToken);
    }

    public async Task<PostPageResponse> UserPostsAsync(Guid viewerId, Guid authorId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        if (!await db.Users.AnyAsync(user => user.Id == authorId && user.IsActive, cancellationToken))
            throw new ApiException(404, "User not found.");

        return await ReadPageAsync(VisiblePosts.Where(post => post.AuthorId == authorId), viewerId, cursor, limit, cancellationToken);
    }

    public async Task LikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        await EnsureVisibleAsync(postId, cancellationToken);
        var now = time.GetUtcNow();

        // PostgreSQL enforces the composite key even when requests arrive simultaneously.
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "PostLikes" ("PostId", "UserId", "CreatedAt")
                VALUES ({postId}, {viewerId}, {now})
                ON CONFLICT ("PostId", "UserId") DO NOTHING
                """, cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ApiException(404, "Post no longer exists.");
        }
    }

    public async Task UnlikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        await EnsureVisibleAsync(postId, cancellationToken);
        await db.PostLikes.Where(like => like.PostId == postId && like.UserId == viewerId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<PostPageResponse> ReadPageAsync(IQueryable<Post> posts, Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        if (PostCursor.Decode(cursor) is { } point)
        {
            posts = posts.Where(post => EF.Functions.LessThan(
                ValueTuple.Create(post.CreatedAt, post.Id), ValueTuple.Create(point.CreatedAt, point.Id)));
        }

        var ordered = posts.OrderByDescending(post => post.CreatedAt).ThenByDescending(post => post.Id);
        var items = await Project(ordered, viewerId).Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = items.Count > limit;
        if (hasMore)
            items.RemoveAt(limit);

        var next = hasMore ? new PostCursor(items[^1].CreatedAt, items[^1].Id).Encode() : null;
        return new PostPageResponse(items, next);
    }

    private static IQueryable<PostResponse> Project(IQueryable<Post> posts, Guid viewerId) => posts.Select(post => new PostResponse(
        post.Id,
        new PostAuthorResponse(post.AuthorId, post.Author.UserName!, post.Author.DisplayName, post.Author.AvatarUrl),
        post.Content,
        post.CreatedAt,
        post.UpdatedAt,
        post.Likes.Count(),
        post.Likes.Any(like => like.UserId == viewerId)));

    private async Task EnsureVisibleAsync(Guid postId, CancellationToken cancellationToken)
    {
        if (!await VisiblePosts.AnyAsync(post => post.Id == postId, cancellationToken))
            throw new ApiException(404, "Post not found.");
    }

    private async Task ThrowWriteFailureAsync(Guid postId, CancellationToken cancellationToken)
    {
        if (!await VisiblePosts.AnyAsync(post => post.Id == postId, cancellationToken))
            throw new ApiException(404, "Post not found.");

        throw new ApiException(403, "Only the author can change this post.");
    }

    private static string ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > Post.MaxContentLength || content.Contains('\0'))
            throw new ApiException(400, $"Post content must contain 1–{Post.MaxContentLength} characters and no null characters.");

        return content.Trim();
    }
}
