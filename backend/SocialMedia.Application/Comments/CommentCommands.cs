using SocialMedia.Domain.Content;

namespace SocialMedia.Application.Comments;

public sealed class CommentCommands(ICommentStore comments, TimeProvider time)
{
    public const int MaxContentLength = ContentRules.CommentLimit;

    public Task<CommentResult> CreateAsync(Guid viewerId, Guid postId, string content, Guid? parentCommentId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("CommentCommands.CreateAsync");
        return comments.CreateAsync(viewerId, postId, Guid.NewGuid(), Normalize(content), parentCommentId, time.GetUtcNow(), cancellationToken);
    }

    public Task<CommentResult> UpdateAsync(Guid viewerId, Guid commentId, string content, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("CommentCommands.UpdateAsync");
        return comments.UpdateAsync(viewerId, commentId, Normalize(content), time.GetUtcNow(), cancellationToken);
    }

    public Task DeleteAsync(Guid viewerId, Guid commentId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("CommentCommands.DeleteAsync");
        return comments.DeleteAsync(viewerId, commentId, time.GetUtcNow(), cancellationToken);
    }

    private static string Normalize(string content) => ContentRules.TryNormalize(content, MaxContentLength, out var normalized)
        ? normalized : throw new UseCaseException(ErrorKind.Validation, $"Comment content must contain 1–{MaxContentLength} characters and no null characters.");
}
