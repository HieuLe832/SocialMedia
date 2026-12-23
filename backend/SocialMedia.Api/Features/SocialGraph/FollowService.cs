using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Notifications;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.SocialGraph;

public sealed class FollowService(AppDbContext db, Visibility visibility, NotificationWriter notifications, TimeProvider time, SocialPairLock pairLock)
{
    public async Task FollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (viewerId == targetId)
            throw new ApiException(400, "You cannot follow yourself.");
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
                notifications.Add(NotificationType.Follow, targetId, viewerId);
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ApiException(404, "User no longer exists.");
        }
    }

    public async Task UnfollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (viewerId == targetId)
            throw new ApiException(400, "You cannot unfollow yourself.");

        await db.Follows.Where(follow => follow.FollowerId == viewerId && follow.FolloweeId == targetId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<PageResponse<UserSummaryResponse>> FollowersAsync(Guid viewerId, Guid targetId, int page, int pageSize, CancellationToken cancellationToken)
    {
        await visibility.EnsureUserAsync(viewerId, targetId, cancellationToken);
        var visibleUsers = visibility.Users(viewerId).Select(user => user.Id);
        var followers = await db.Follows.AsNoTracking().Where(follow => follow.FolloweeId == targetId && visibleUsers.Contains(follow.FollowerId))
            .OrderByDescending(follow => follow.CreatedAt).ThenBy(follow => follow.FollowerId)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(follow => new UserSummaryResponse(follow.FollowerId, follow.Follower.UserName!, follow.Follower.DisplayName, follow.Follower.AvatarUrl))
            .ToListAsync(cancellationToken);
        return new PageResponse<UserSummaryResponse>(followers.Take(pageSize).ToArray(), page, pageSize, followers.Count > pageSize);
    }

    public async Task<PageResponse<UserSummaryResponse>> FollowingAsync(Guid viewerId, Guid targetId, int page, int pageSize, CancellationToken cancellationToken)
    {
        await visibility.EnsureUserAsync(viewerId, targetId, cancellationToken);
        var visibleUsers = visibility.Users(viewerId).Select(user => user.Id);
        var following = await db.Follows.AsNoTracking().Where(follow => follow.FollowerId == targetId && visibleUsers.Contains(follow.FolloweeId))
            .OrderByDescending(follow => follow.CreatedAt).ThenBy(follow => follow.FolloweeId)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(follow => new UserSummaryResponse(follow.FolloweeId, follow.Followee.UserName!, follow.Followee.DisplayName, follow.Followee.AvatarUrl))
            .ToListAsync(cancellationToken);
        return new PageResponse<UserSummaryResponse>(following.Take(pageSize).ToArray(), page, pageSize, following.Count > pageSize);
    }
}
