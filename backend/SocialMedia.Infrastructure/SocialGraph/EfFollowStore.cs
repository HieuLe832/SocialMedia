using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.SocialGraph;
using SocialMedia.Application.Users;
using SocialMedia.Domain.Notifications;
using SocialMedia.Infrastructure.Notifications;

namespace SocialMedia.Infrastructure.SocialGraph;

internal sealed class EfFollowStore(AppDbContext db, Visibility visibility, NotificationWriter notifications, TimeProvider time, SocialPairLock pairLock) : IFollowStore
{
    public async Task FollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfFollowStore.FollowAsync");
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await pairLock.AcquireAsync(viewerId, targetId, cancellationToken);
            await visibility.EnsureUserAsync(viewerId, targetId, cancellationToken);
            var now = time.GetUtcNow();
            var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Follows" ("FollowerId", "FolloweeId", "CreatedAt")
                VALUES ({viewerId}, {targetId}, {now})
                ON CONFLICT ("FollowerId", "FolloweeId") DO NOTHING
                """, cancellationToken);
            if (inserted != 0)
            {
                notifications.Add(NotificationPolicy.Follow(targetId, viewerId));
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new UseCaseException(ErrorKind.NotFound, "User no longer exists.");
        }
    }

    public async Task UnfollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfFollowStore.UnfollowAsync");
        await db.Follows.Where(follow => follow.FollowerId == viewerId && follow.FolloweeId == targetId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<PageResult<UserSummary>> FollowersAsync(Guid viewerId, Guid targetId, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfFollowStore.FollowersAsync");
        await visibility.EnsureUserAsync(viewerId, targetId, cancellationToken);
        var followers = db.Follows.AsNoTracking().Where(follow => follow.FolloweeId == targetId)
            .OrderByDescending(follow => follow.CreatedAt).ThenBy(follow => follow.FollowerId)
            .Select(follow => follow.Follower);
        return await visibility.UserPageAsync(viewerId, followers, page, pageSize, cancellationToken);
    }

    public async Task<PageResult<UserSummary>> FollowingAsync(Guid viewerId, Guid targetId, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfFollowStore.FollowingAsync");
        await visibility.EnsureUserAsync(viewerId, targetId, cancellationToken);
        var following = db.Follows.AsNoTracking().Where(follow => follow.FollowerId == targetId)
            .OrderByDescending(follow => follow.CreatedAt).ThenBy(follow => follow.FolloweeId)
            .Select(follow => follow.Followee);
        return await visibility.UserPageAsync(viewerId, following, page, pageSize, cancellationToken);
    }
}
