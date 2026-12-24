using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Comments;
using SocialMedia.Application.Users;
using SocialMedia.Domain.Notifications;
using SocialMedia.Infrastructure.Notifications;

namespace SocialMedia.Infrastructure.Comments;

internal sealed class EfCommentStore(AppDbContext db, Visibility visibility, NotificationWriter notifications) : ICommentStore
{
    public async Task<CommentResult> CreateAsync(Guid viewerId, Guid postId, Guid commentId, string content, Guid? parentCommentId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfCommentStore.CreateAsync");
        var postAuthorId = await visibility.Posts(viewerId).Where(post => post.Id == postId)
            .Select(post => (Guid?)post.AuthorId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "Post not found.");

        Guid? parentAuthorId = null;
        if (parentCommentId is { } parentId)
        {
            parentAuthorId = await visibility.Comments(viewerId)
                .Where(comment => comment.Id == parentId && comment.PostId == postId && comment.ParentCommentId == null && comment.DeletedAt == null)
                .Select(comment => (Guid?)comment.AuthorId).SingleOrDefaultAsync(cancellationToken)
                ?? throw new UseCaseException(ErrorKind.Validation, "Parent must be a visible, non-deleted root comment on this post.");
        }

        var comment = new Comment
        {
            Id = commentId,
            PostId = postId,
            AuthorId = viewerId,
            ParentCommentId = parentCommentId,
            Content = content,
            CreatedAt = now
        };
        db.Comments.Add(comment);
        notifications.Add(NotificationPolicy.Comment(postAuthorId, parentAuthorId, viewerId, postId, comment.Id));
        try
        {
            // The comment and its notification are committed together by SaveChanges.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new UseCaseException(ErrorKind.NotFound, "Post or parent comment no longer exists.");
        }
        return await GetAsync(viewerId, comment.Id, cancellationToken);
    }

    public async Task<CommentPageResult> ListAsync(Guid viewerId, Guid postId, Guid? parentCommentId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfCommentStore.ListAsync");
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        var visible = visibility.Comments(viewerId).Where(comment => comment.PostId == postId);
        var active = visible.Where(comment => comment.DeletedAt == null);
        IQueryable<Comment> comments;
        if (parentCommentId is { } parentId)
        {
            if (!await visible.AnyAsync(comment => comment.Id == parentId && comment.ParentCommentId == null, cancellationToken))
                throw new UseCaseException(ErrorKind.NotFound, "Root comment not found on this post.");
            comments = active.Where(comment => comment.ParentCommentId == parentId);
        }
        else
        {
            comments = visible.Where(comment => comment.ParentCommentId == null &&
                (comment.DeletedAt == null || active.Any(reply => reply.ParentCommentId == comment.Id)));
        }

        if (TimelineCursor.Decode(cursor) is { } point)
        {
            comments = comments.Where(comment => EF.Functions.LessThan(
                ValueTuple.Create(comment.CreatedAt, comment.Id), ValueTuple.Create(point.CreatedAt, point.Id)));
        }

        var items = await Project(comments.OrderByDescending(comment => comment.CreatedAt).ThenByDescending(comment => comment.Id), viewerId)
            .Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = items.Count > limit;
        if (hasMore)
            items.RemoveAt(limit);
        var next = hasMore ? TimelineCursor.Encode(new TimelinePosition(items[^1].CreatedAt, items[^1].Id)) : null;
        return new CommentPageResult(items, next);
    }

    public async Task<CommentResult> UpdateAsync(Guid viewerId, Guid commentId, string content, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfCommentStore.UpdateAsync");
        var changed = await visibility.Comments(viewerId)
            .Where(comment => comment.Id == commentId && comment.AuthorId == viewerId && comment.DeletedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(comment => comment.Content, content)
                .SetProperty(comment => comment.UpdatedAt, now), cancellationToken);
        if (changed == 0)
            await ThrowWriteFailureAsync(viewerId, commentId, cancellationToken);
        return await GetAsync(viewerId, commentId, cancellationToken);
    }

    public async Task DeleteAsync(Guid viewerId, Guid commentId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfCommentStore.DeleteAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var deleted = await visibility.Comments(viewerId)
            .Where(comment => comment.Id == commentId && comment.AuthorId == viewerId && comment.DeletedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(comment => comment.Content, string.Empty)
                .SetProperty(comment => comment.DeletedAt, now), cancellationToken);
        if (deleted == 0)
            await ThrowWriteFailureAsync(viewerId, commentId, cancellationToken);
        await db.Notifications.Where(notification => notification.CommentId == commentId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<CommentResult> GetAsync(Guid viewerId, Guid commentId, CancellationToken cancellationToken) =>
        await Project(visibility.Comments(viewerId).Where(comment => comment.Id == commentId && comment.DeletedAt == null), viewerId)
            .SingleOrDefaultAsync(cancellationToken) ?? throw new UseCaseException(ErrorKind.NotFound, "Comment not found.");

    private IQueryable<CommentResult> Project(IQueryable<Comment> comments, Guid viewerId)
    {
        var active = visibility.Comments(viewerId).Where(comment => comment.DeletedAt == null);
        return comments.Select(comment => new CommentResult(comment.Id, comment.PostId, comment.ParentCommentId,
            new UserSummary(comment.AuthorId, comment.Author.UserName!, comment.Author.DisplayName, comment.Author.AvatarUrl),
            comment.DeletedAt == null ? comment.Content : null, comment.CreatedAt, comment.UpdatedAt, comment.DeletedAt != null,
            active.Count(reply => reply.ParentCommentId == comment.Id)));
    }

    private async Task ThrowWriteFailureAsync(Guid viewerId, Guid commentId, CancellationToken cancellationToken)
    {
        if (!await visibility.Comments(viewerId).AnyAsync(comment => comment.Id == commentId && comment.DeletedAt == null, cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "Comment not found.");
        throw new UseCaseException(ErrorKind.Forbidden, "Only the author can change this comment.");
    }
}
