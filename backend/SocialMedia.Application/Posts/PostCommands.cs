using SocialMedia.Domain.Content;

namespace SocialMedia.Application.Posts;

public sealed class PostCommands(IPostWrites writes, IPostQueries queries, TimeProvider time)
{
    public const int MaxContentLength = ContentRules.PostLimit;

    public async Task<PostResult> CreateAsync(Guid authorId, string content, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("PostCommands.CreateAsync");
        var normalized = Normalize(content);
        var id = Guid.NewGuid();
        await writes.CreateAsync(authorId, id, normalized, time.GetUtcNow(), cancellationToken);
        return await queries.GetAsync(authorId, id, cancellationToken);
    }

    public async Task<PostResult> UpdateAsync(Guid viewerId, Guid postId, string content, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("PostCommands.UpdateAsync");
        await writes.UpdateAsync(viewerId, postId, Normalize(content), time.GetUtcNow(), cancellationToken);
        return await queries.GetAsync(viewerId, postId, cancellationToken);
    }

    private static string Normalize(string content) => ContentRules.TryNormalize(content, MaxContentLength, out var normalized)
        ? normalized : throw new UseCaseException(ErrorKind.Validation, $"Post content must contain 1–{MaxContentLength} characters and no null characters.");
}
