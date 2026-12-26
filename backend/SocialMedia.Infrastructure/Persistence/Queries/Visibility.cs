using Microsoft.EntityFrameworkCore;
using SocialMedia.Application;
using SocialMedia.Application.Users;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;

namespace SocialMedia.Infrastructure.Persistence;

internal sealed class Visibility(AppDbContext db)
{
    public IQueryable<AppUser> Users(Guid viewerId) => db.Users.AsNoTracking()
        .Where(user => user.IsActive && !db.Blocks.Any(block =>
            (block.BlockerId == viewerId && block.BlockedId == user.Id) ||
            (block.BlockerId == user.Id && block.BlockedId == viewerId)));

    public async Task<PageResult<UserSummary>> UserPageAsync(Guid viewerId, IQueryable<AppUser> orderedUsers,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var visibleIds = Users(viewerId).Select(user => user.Id);
        var users = await orderedUsers.Where(user => visibleIds.Contains(user.Id))
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(user => new UserSummary(user.Id, user.UserName!, user.DisplayName, user.AvatarUrl))
            .ToListAsync(cancellationToken);
        return new PageResult<UserSummary>(users.Take(pageSize).ToArray(), page, pageSize, users.Count > pageSize);
    }

    public IQueryable<Post> Posts(Guid viewerId)
    {
        var users = Users(viewerId).Select(user => user.Id);
        return db.Posts.AsNoTracking().Where(post => !post.IsHidden && users.Contains(post.AuthorId));
    }

    // A deleted root remains visible as a placeholder for its existing replies.
    public IQueryable<Comment> Comments(Guid viewerId)
    {
        var users = Users(viewerId).Select(user => user.Id);
        var posts = Posts(viewerId).Select(post => post.Id);
        return db.Comments.AsNoTracking().Where(comment => !comment.IsHidden && posts.Contains(comment.PostId)
            && users.Contains(comment.AuthorId) && (comment.ParentCommentId == null ||
                (!comment.Parent!.IsHidden && users.Contains(comment.Parent.AuthorId))));
    }

    public async Task EnsureUserAsync(Guid viewerId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await Users(viewerId).AnyAsync(user => user.Id == userId, cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "User not found.");
    }

    public async Task EnsurePostAsync(Guid viewerId, Guid postId, CancellationToken cancellationToken)
    {
        if (!await Posts(viewerId).AnyAsync(post => post.Id == postId, cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "Post not found.");
    }
}
