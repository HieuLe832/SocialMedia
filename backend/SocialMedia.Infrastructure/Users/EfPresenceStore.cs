using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Application.Users;

namespace SocialMedia.Infrastructure.Users;

internal sealed class EfPresenceStore(AppDbContext db) : IPresenceStore
{
    public async Task<IReadOnlyList<PresencePeer>> VisiblePeersAsync(Guid userId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPresenceStore.VisiblePeersAsync");
        return await db.Users.AsNoTracking()
            .Where(user => user.Id != userId && user.IsActive)
            .Where(user =>
                (db.Follows.Any(follow => follow.FollowerId == userId && follow.FolloweeId == user.Id) &&
                 db.Follows.Any(follow => follow.FollowerId == user.Id && follow.FolloweeId == userId)) ||
                db.Conversations.Any(conversation =>
                    ((conversation.FirstUserId == userId && conversation.SecondUserId == user.Id) ||
                     (conversation.FirstUserId == user.Id && conversation.SecondUserId == userId)) &&
                    conversation.Messages.Any(message => message.SenderId == userId) &&
                    conversation.Messages.Any(message => message.SenderId == user.Id)))
            .Where(user => !db.Blocks.Any(block =>
                (block.BlockerId == userId && block.BlockedId == user.Id) ||
                (block.BlockerId == user.Id && block.BlockedId == userId)))
            .Select(user => new PresencePeer(user.Id, user.LastSeenAt))
            .ToListAsync(cancellationToken);
    }

    public async Task SaveLastSeenAsync(Guid userId, DateTimeOffset lastSeenAt, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPresenceStore.SaveLastSeenAsync");
        await db.Users.Where(user => user.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.LastSeenAt, lastSeenAt), cancellationToken);
    }
}