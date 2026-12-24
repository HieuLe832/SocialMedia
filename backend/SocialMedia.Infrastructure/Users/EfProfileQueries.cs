using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Users;

namespace SocialMedia.Infrastructure.Users;

internal sealed class EfProfileQueries(AppDbContext db, Visibility visibility) : IProfileQueries
{
    public async Task<ProfileResult> GetProfileAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfProfileQueries.GetProfileAsync");
        return await ProjectProfiles(visibility.Users(viewerId).Where(user => user.Id == id), viewerId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "User not found.");
    }

    public async Task<PageResult<ProfileResult>> SearchAsync(Guid viewerId, string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfProfileQueries.SearchAsync");
        var term = query.Trim().ToLowerInvariant();
        if (term.Length == 0)
            throw new UseCaseException(ErrorKind.Validation, "Enter a search query.");

        var matchingUsers = visibility.Users(viewerId)
            .Where(user => user.UserName!.ToLower().Contains(term) || user.DisplayName.ToLower().Contains(term))
            .OrderBy(user => user.NormalizedUserName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1);
        var matches = await ProjectProfiles(matchingUsers, viewerId).ToListAsync(cancellationToken);
        return new PageResult<ProfileResult>(matches.Take(pageSize).ToArray(), page, pageSize, matches.Count > pageSize);
    }

    public async Task<PageResult<UserSuggestionResult>> SuggestionsAsync(Guid viewerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfProfileQueries.SuggestionsAsync");
        var visible = visibility.Users(viewerId);
        var visibleIds = visible.Select(user => user.Id);
        var followed = db.Follows.Where(follow => follow.FollowerId == viewerId && visibleIds.Contains(follow.FolloweeId))
            .Select(follow => follow.FolloweeId);
        var candidates = await visible.Where(user => user.Id != viewerId && !followed.Contains(user.Id))
            .Select(user => new
            {
                User = user,
                Mutual = db.Follows.Count(follow => follow.FolloweeId == user.Id && followed.Contains(follow.FollowerId)),
                Followers = db.Follows.Count(follow => follow.FolloweeId == user.Id && visibleIds.Contains(follow.FollowerId))
            })
            .OrderByDescending(item => item.Mutual).ThenByDescending(item => item.Followers).ThenBy(item => item.User.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(item => new UserSuggestionResult(new UserSummary(item.User.Id, item.User.UserName!, item.User.DisplayName, item.User.AvatarUrl),
                item.Mutual, item.Followers)).ToListAsync(cancellationToken);
        return new PageResult<UserSuggestionResult>(candidates.Take(pageSize).ToArray(), page, pageSize, candidates.Count > pageSize);
    }

    private IQueryable<ProfileResult> ProjectProfiles(IQueryable<AppUser> profiles, Guid viewerId)
    {
        var visibleUsers = visibility.Users(viewerId).Select(user => user.Id);
        var visiblePosts = visibility.Posts(viewerId);
        return profiles.Select(user => new ProfileResult(user.Id, user.UserName!, user.DisplayName, user.Bio, user.AvatarUrl, user.CreatedAt,
            db.Follows.Count(follow => follow.FolloweeId == user.Id && visibleUsers.Contains(follow.FollowerId)),
            db.Follows.Count(follow => follow.FollowerId == user.Id && visibleUsers.Contains(follow.FolloweeId)),
            db.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == user.Id),
            visiblePosts.Where(post => post.AuthorId == user.Id && post.IsPinned).Select(post => (Guid?)post.Id).FirstOrDefault()));
    }
}
