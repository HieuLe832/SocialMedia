using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Posts;

namespace SocialMedia.Infrastructure.Posts;

internal sealed class EfPostQueries(AppDbContext db, Visibility visibility) : IPostQueries
{
    public async Task<PostResult> GetAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostQueries.GetAsync");
        return await Project(visibility.Posts(viewerId).Where(post => post.Id == postId), viewerId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "Post not found.");
    }

    public async Task<PostImage> GetImageAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        return await visibility.Posts(viewerId)
            .Where(post => post.Id == postId && post.ImageContentType != null)
            .Select(post => new PostImage(post.ImageData!, post.ImageContentType!))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "Post image not found.");
    }

    public Task<PostPageResult> FeedAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostQueries.FeedAsync");
        var posts = visibility.Posts(viewerId).Where(post => post.AuthorId == viewerId ||
            db.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == post.AuthorId));
        return ReadPageAsync(posts, viewerId, cursor, limit, cancellationToken);
    }

    public async Task<PostPageResult> UserPostsAsync(Guid viewerId, Guid authorId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostQueries.UserPostsAsync");
        await visibility.EnsureUserAsync(viewerId, authorId, cancellationToken);
        return await ReadPageAsync(visibility.Posts(viewerId).Where(post => post.AuthorId == authorId), viewerId, cursor, limit, cancellationToken);
    }

    public Task<PostPageResult> SearchAsync(Guid viewerId, string query, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostQueries.SearchAsync");
        var term = query.Trim().ToLowerInvariant();
        if (term.Length == 0 || term.Contains('\0'))
            throw new UseCaseException(ErrorKind.Validation, "Enter a search query.");
        return ReadPageAsync(visibility.Posts(viewerId).Where(post => post.Content.ToLower().Contains(term)), viewerId, cursor, limit, cancellationToken);
    }

    private async Task<PostPageResult> ReadPageAsync(IQueryable<Post> posts, Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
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

        var next = hasMore ? TimelineCursor.Encode(new TimelinePosition(items[^1].CreatedAt, items[^1].Id)) : null;
        return new PostPageResult(items, next);
    }

    public IQueryable<PostResult> Project(IQueryable<Post> posts, Guid viewerId)
    {
        var users = visibility.Users(viewerId).Select(user => user.Id);
        var comments = visibility.Comments(viewerId).Where(comment => comment.DeletedAt == null);
        return posts.Select(post => new PostResult(
            post.Id,
            new PostAuthor(post.AuthorId, post.Author.UserName!, post.Author.DisplayName, post.Author.AvatarUrl),
            post.Content,
            post.CreatedAt,
            post.UpdatedAt,
            post.Likes.Count(like => users.Contains(like.UserId)),
            post.Likes.Any(like => like.UserId == viewerId),
            comments.Count(comment => comment.PostId == post.Id),
            post.Bookmarks.Where(bookmark => bookmark.UserId == viewerId).Select(bookmark => (DateTimeOffset?)bookmark.CreatedAt).FirstOrDefault(),
            post.IsPinned,
            post.ImageContentType != null));
    }
}
