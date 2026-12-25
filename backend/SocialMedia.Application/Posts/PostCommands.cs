using SocialMedia.Domain.Content;

namespace SocialMedia.Application.Posts;

public sealed class PostCommands(IPostWrites writes, IPostQueries queries, TimeProvider time)
{
    public const int MaxContentLength = ContentRules.PostLimit;
    public const int MaxImageSize = 2 * 1024 * 1024;

    public async Task<PostResult> CreateAsync(Guid authorId, string content, byte[]? image, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("PostCommands.CreateAsync");
        var normalized = Normalize(content);
        var id = Guid.NewGuid();
        await writes.CreateAsync(authorId, id, normalized, ValidateImage(image), time.GetUtcNow(), cancellationToken);
        return await queries.GetAsync(authorId, id, cancellationToken);
    }

    public async Task<PostResult> UpdateAsync(Guid viewerId, Guid postId, string content, byte[]? image, bool removeImage, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("PostCommands.UpdateAsync");
        if (removeImage && image is not null)
            throw new UseCaseException(ErrorKind.Validation, "Choose to replace or remove the image.");
        await writes.UpdateAsync(viewerId, postId, Normalize(content), ValidateImage(image), removeImage, time.GetUtcNow(), cancellationToken);
        return await queries.GetAsync(viewerId, postId, cancellationToken);
    }

    private static string Normalize(string content) => ContentRules.TryNormalize(content, MaxContentLength, out var normalized)
        ? normalized : throw new UseCaseException(ErrorKind.Validation, $"Post content must contain 1–{MaxContentLength} characters and no null characters.");

    private static PostImage? ValidateImage(byte[]? data)
    {
        if (data is null)
            return null;
        if (data.Length > MaxImageSize || ImageFormat.DetectContentType(data) is not { } contentType)
            throw new UseCaseException(ErrorKind.Validation, "Post image must be a JPEG, PNG or WebP image of at most 2 MB.");
        return new PostImage(data, contentType);
    }
}
