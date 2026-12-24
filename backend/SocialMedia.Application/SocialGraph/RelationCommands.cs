namespace SocialMedia.Application.SocialGraph;

public sealed class RelationCommands(IFollowStore follows, IBlockStore blocks)
{
    public Task FollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("RelationCommands.FollowAsync");
        EnsureOther(viewerId, targetId, "follow");
        return follows.FollowAsync(viewerId, targetId, cancellationToken);
    }

    public Task UnfollowAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("RelationCommands.UnfollowAsync");
        EnsureOther(viewerId, targetId, "unfollow");
        return follows.UnfollowAsync(viewerId, targetId, cancellationToken);
    }

    public Task BlockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("RelationCommands.BlockAsync");
        EnsureOther(viewerId, targetId, "block");
        return blocks.BlockAsync(viewerId, targetId, cancellationToken);
    }

    public Task UnblockAsync(Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("RelationCommands.UnblockAsync");
        EnsureOther(viewerId, targetId, "unblock");
        return blocks.UnblockAsync(viewerId, targetId, cancellationToken);
    }

    private static void EnsureOther(Guid viewerId, Guid targetId, string action)
    {
        if (viewerId == targetId)
            throw new UseCaseException(ErrorKind.Validation, $"You cannot {action} yourself.");
    }
}
