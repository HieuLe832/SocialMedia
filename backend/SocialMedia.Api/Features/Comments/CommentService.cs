using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Notifications;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Comments;

public sealed class CommentService(AppDbContext db, Visibility visibility, NotificationWriter notifications, TimeProvider time)
{
    public async Task<CommentResponse> CreateAsync(Guid viewerId, Guid postId, CreateCommentRequest request, CancellationToken cancellationToken)
    {
        var content = ValidateContent(request.Content);
        var recipientId = await visibility.Posts(viewerId).Where(post => post.Id == postId)
            .Select(post => (Guid?)post.AuthorId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new ApiException(404, "Post not found.");

        var type = NotificationType.Comment;
        if (request.ParentCommentId is { } parentId)
        {
            recipientId = await visibility.Comments(viewerId)
                .Where(comment => comment.Id == parentId && comment.PostId == postId && comment.ParentCommentId == null && comment.DeletedAt == null)
                .Select(comment => (Guid?)comment.AuthorId).SingleOrDefaultAsync(cancellationToken)
                ?? throw new ApiException(400, "Parent must be a visible, non-deleted root comment on this post.");
            type = NotificationType.Reply;
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            PostId = postId,
            AuthorId = viewerId,
            ParentCommentId = request.ParentCommentId,
            Content = content,
            CreatedAt = time.GetUtcNow()
        };
        db.Comments.Add(comment);
        notifications.Add(type, recipientId, viewerId, postId, comment.Id);
        try
        {
            // The comment and its notification are committed together by SaveChanges.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ApiException(404, "Post or parent comment no longer exists.");
        }
        return await GetAsync(viewerId, comment.Id, cancellationToken);
    }

    public async Task<CommentPageResponse> ListAsync(Guid viewerId, Guid postId, Guid? parentCommentId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        await visibility.EnsurePostAsync(viewerId, postId, cancellationToken);
        var visible = visibility.Comments(viewerId).Where(comment => comment.PostId == postId);
        var active = visible.Where(comment => comment.DeletedAt == null);
        IQueryable<Comment> comments;
        if (parentCommentId is { } parentId)
        {
            if (!await visible.AnyAsync(comment => comment.Id == parentId && comment.ParentCommentId == null, cancellationToken))
                throw new ApiException(404, "Root comment not found on this post.");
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
        var next = hasMore ? new TimelineCursor(items[^1].CreatedAt, items[^1].Id).Encode() : null;
        return new CommentPageResponse(items, next);
    }

    public async Task<CommentResponse> UpdateAsync(Guid viewerId, Guid commentId, UpdateCommentRequest request, CancellationToken cancellationToken)
    {
        var content = ValidateContent(request.Content);
        var now = time.GetUtcNow();
        var changed = await visibility.Comments(viewerId)
            .Where(comment => comment.Id == commentId && comment.AuthorId == viewerId && comment.DeletedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(comment => comment.Content, content)
                .SetProperty(comment => comment.UpdatedAt, now), cancellationToken);
        if (changed == 0)
            await ThrowWriteFailureAsync(viewerId, commentId, cancellationToken);
        return await GetAsync(viewerId, commentId, cancellationToken);
    }

    public async Task DeleteAsync(Guid viewerId, Guid commentId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = time.GetUtcNow();
        var deleted = await visibility.Comments(viewerId)
            .Where(comment => comment.Id == commentId && comment.AuthorId == viewerId && comment.DeletedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(comment => comment.Content, string.Empty)
                .SetProperty(comment => comment.DeletedAt, now), cancellationToken);
        if (deleted == 0)
            await ThrowWriteFailureAsync(viewerId, commentId, cancellationToken);
        await db.Notifications.Where(notification => notification.CommentId == commentId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<CommentResponse> GetAsync(Guid viewerId, Guid commentId, CancellationToken cancellationToken) =>
        await Project(visibility.Comments(viewerId).Where(comment => comment.Id == commentId && comment.DeletedAt == null), viewerId)
            .SingleOrDefaultAsync(cancellationToken) ?? throw new ApiException(404, "Comment not found.");

    private IQueryable<CommentResponse> Project(IQueryable<Comment> comments, Guid viewerId)
    {
        var active = visibility.Comments(viewerId).Where(comment => comment.DeletedAt == null);
        return comments.Select(comment => new CommentResponse(comment.Id, comment.PostId, comment.ParentCommentId,
            new UserSummaryResponse(comment.AuthorId, comment.Author.UserName!, comment.Author.DisplayName, comment.Author.AvatarUrl),
            comment.DeletedAt == null ? comment.Content : null, comment.CreatedAt, comment.UpdatedAt, comment.DeletedAt != null,
            active.Count(reply => reply.ParentCommentId == comment.Id)));
    }

    private async Task ThrowWriteFailureAsync(Guid viewerId, Guid commentId, CancellationToken cancellationToken)
    {
        if (!await visibility.Comments(viewerId).AnyAsync(comment => comment.Id == commentId && comment.DeletedAt == null, cancellationToken))
            throw new ApiException(404, "Comment not found.");
        throw new ApiException(403, "Only the author can change this comment.");
    }

    private static string ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > Comment.MaxContentLength || content.Contains('\0'))
            throw new ApiException(400, $"Comment content must contain 1–{Comment.MaxContentLength} characters and no null characters.");
        return content.Trim();
    }
}
