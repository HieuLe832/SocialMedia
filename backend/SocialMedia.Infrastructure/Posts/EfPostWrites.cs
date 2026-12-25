using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Posts;

namespace SocialMedia.Infrastructure.Posts;

internal sealed class EfPostWrites(AppDbContext db, Visibility visibility) : IPostWrites
{
    public async Task CreateAsync(Guid authorId, Guid postId, string content, PostImage? image, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostWrites.CreateAsync");
        db.Posts.Add(new Post { Id = postId, AuthorId = authorId, Content = content, CreatedAt = now,
            ImageData = image?.Data, ImageContentType = image?.ContentType });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Guid viewerId, Guid postId, string content, PostImage? image, bool removeImage, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostWrites.UpdateAsync");
        var posts = visibility.Posts(viewerId).Where(post => post.Id == postId && post.AuthorId == viewerId);
        var changed = image is not null || removeImage
            ? await posts.ExecuteUpdateAsync(update => update.SetProperty(post => post.Content, content)
                .SetProperty(post => post.UpdatedAt, now)
                .SetProperty(post => post.ImageData, image == null ? null : image.Data)
                .SetProperty(post => post.ImageContentType, image == null ? null : image.ContentType), cancellationToken)
            : await posts.ExecuteUpdateAsync(update => update.SetProperty(post => post.Content, content)
                .SetProperty(post => post.UpdatedAt, now), cancellationToken);
        if (changed == 0)
            await ThrowWriteFailureAsync(viewerId, postId, cancellationToken);

    }

    public async Task DeleteAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostWrites.DeleteAsync");
        var deleted = await visibility.Posts(viewerId).Where(post => post.Id == postId && post.AuthorId == viewerId)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
            await ThrowWriteFailureAsync(viewerId, postId, cancellationToken);
    }

    public async Task PinAsync(Guid viewerId, Guid? postId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfPostWrites.PinAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Serialize changes to the one pinned post for this account.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Users\" WHERE \"Id\" = {viewerId} FOR UPDATE", cancellationToken);
        await db.Posts.Where(post => post.AuthorId == viewerId && post.IsPinned)
            .ExecuteUpdateAsync(update => update.SetProperty(post => post.IsPinned, false), cancellationToken);
        if (postId is { } id)
        {
            var changed = await visibility.Posts(viewerId).Where(post => post.Id == id && post.AuthorId == viewerId)
                .ExecuteUpdateAsync(update => update.SetProperty(post => post.IsPinned, true), cancellationToken);
            if (changed == 0)
                await ThrowWriteFailureAsync(viewerId, id, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task ThrowWriteFailureAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        throw new UseCaseException(ErrorKind.Forbidden, "Only the author can change this post.");
    }
}
