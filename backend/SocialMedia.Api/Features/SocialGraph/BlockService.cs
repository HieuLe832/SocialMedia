using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.SocialGraph;

public sealed class BlockService(AppDbContext db, SocialPairLock pairLock, TimeProvider time)
{
    public async Task BlockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (viewerId == targetId)
            throw new ApiException(400, "You cannot block yourself.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await pairLock.AcquireAsync(viewerId, targetId, cancellationToken);
        if (!await db.Users.AnyAsync(user => user.Id == targetId, cancellationToken))
            throw new ApiException(404, "User not found.");
        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Blocks" ("BlockerId", "BlockedId", "CreatedAt")
            VALUES ({viewerId}, {targetId}, {now})
            ON CONFLICT ("BlockerId", "BlockedId") DO NOTHING
            """, cancellationToken);
        await db.Follows.Where(follow => (follow.FollowerId == viewerId && follow.FolloweeId == targetId) ||
                (follow.FollowerId == targetId && follow.FolloweeId == viewerId)).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UnblockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (viewerId == targetId)
            throw new ApiException(400, "You cannot unblock yourself.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await pairLock.AcquireAsync(viewerId, targetId, cancellationToken);
        await db.Blocks.Where(block => block.BlockerId == viewerId && block.BlockedId == targetId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PageResponse<UserSummaryResponse>> ListAsync(Guid viewerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var blocks = await db.Blocks.AsNoTracking().Where(block => block.BlockerId == viewerId)
            .OrderByDescending(block => block.CreatedAt).ThenBy(block => block.BlockedId)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(block => new UserSummaryResponse(block.BlockedId, block.Blocked.UserName!, block.Blocked.DisplayName, block.Blocked.AvatarUrl))
            .ToListAsync(cancellationToken);
        return new PageResponse<UserSummaryResponse>(blocks.Take(pageSize).ToArray(), page, pageSize, blocks.Count > pageSize);
    }
}
