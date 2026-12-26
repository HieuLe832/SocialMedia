using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Posts;
using SocialMedia.Application.Users;
using Npgsql;
using SocialMedia.Domain.Notifications;
using SocialMedia.Infrastructure.Notifications;

namespace SocialMedia.Infrastructure.Posts;

internal sealed class EfPostLikes(AppDbContext db, Visibility visibility, TimeProvider time, NotificationWriter notifications) : IPostLikes
{
    public async Task LikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostLikes.LikeAsync");
        var authorId = await visibility.Posts(viewerId).Where(post => post.Id == postId)
            .Select(post => (Guid?)post.AuthorId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "Post not found.");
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
                notifications.Add(NotificationPolicy.Like(authorId, viewerId, postId));
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new UseCaseException(ErrorKind.NotFound, "Post no longer exists.");
        }
    }

    public async Task UnlikeAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostLikes.UnlikeAsync");
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        await db.PostLikes.Where(like => like.PostId == postId && like.UserId == viewerId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<PageResult<UserSummary>> LikesAsync(Guid viewerId, Guid postId, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostLikes.LikesAsync");
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        var likers = db.PostLikes.AsNoTracking().Where(like => like.PostId == postId)
            .OrderByDescending(like => like.CreatedAt).ThenBy(like => like.UserId)
            .Select(like => like.User);
        return await visibility.UserPageAsync(viewerId, likers, page, pageSize, cancellationToken);
    }
}
