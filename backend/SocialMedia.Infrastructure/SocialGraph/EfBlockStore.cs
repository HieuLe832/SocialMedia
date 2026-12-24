using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.SocialGraph;
using SocialMedia.Application.Users;

namespace SocialMedia.Infrastructure.SocialGraph;

internal sealed class EfBlockStore(AppDbContext db, SocialPairLock pairLock, TimeProvider time) : IBlockStore
{
    public async Task BlockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfBlockStore.BlockAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await pairLock.AcquireAsync(viewerId, targetId, cancellationToken);
        if (!await db.Users.AnyAsync(user => user.Id == targetId, cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "User not found.");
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
        using var layerActivity = LayerActivity.Start("EfBlockStore.UnblockAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await pairLock.AcquireAsync(viewerId, targetId, cancellationToken);
        await db.Blocks.Where(block => block.BlockerId == viewerId && block.BlockedId == targetId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PageResult<UserSummary>> ListAsync(Guid viewerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfBlockStore.ListAsync");
        var blocks = await db.Blocks.AsNoTracking().Where(block => block.BlockerId == viewerId)
            .OrderByDescending(block => block.CreatedAt).ThenBy(block => block.BlockedId)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(block => new UserSummary(block.BlockedId, block.Blocked.UserName!, block.Blocked.DisplayName, block.Blocked.AvatarUrl))
            .ToListAsync(cancellationToken);
        return new PageResult<UserSummary>(blocks.Take(pageSize).ToArray(), page, pageSize, blocks.Count > pageSize);
    }
}
