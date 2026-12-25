namespace SocialMedia.Application.Users;

public sealed record PresencePeer(Guid UserId, DateTimeOffset? LastSeenAt);

public interface IPresenceStore
{
    // Mutual followers and conversation partners, excluding blocks in either direction.
    Task<IReadOnlyList<PresencePeer>> VisiblePeersAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveLastSeenAsync(Guid userId, DateTimeOffset lastSeenAt, CancellationToken cancellationToken);
}