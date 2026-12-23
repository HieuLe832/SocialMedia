using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Users;

public sealed class UserService(UserManager<AppUser> users, AvatarStorage avatars, ILogger<UserService> logger, AppDbContext db, Visibility visibility)
{
    public async Task<AccountResponse> GetMeAsync(Guid id) => AccountResponse.From(await FindActiveAsync(id));

    public async Task<ProfileResponse> GetProfileAsync(Guid viewerId, Guid id, CancellationToken cancellationToken) =>
        await ProjectProfiles(visibility.Users(viewerId).Where(user => user.Id == id), viewerId).SingleOrDefaultAsync(cancellationToken)
        ?? throw new ApiException(404, "User not found.");

    public async Task<AccountResponse> UpdateAsync(Guid id, UpdateProfileRequest request)
    {
        var user = await FindActiveAsync(id);
        if (request.DisplayName is not null)
        {
            var name = request.DisplayName.Trim();
            if (name.Length == 0)
                throw new ApiException(400, "Display name cannot be empty.");
            user.DisplayName = name;
        }
        if (request.Bio is not null)
            user.Bio = request.Bio.Trim();

        IdentityErrors.EnsureSuccess(await users.UpdateAsync(user));
        return AccountResponse.From(user);
    }

    public async Task<PageResponse<ProfileResponse>> SearchAsync(Guid viewerId, string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var term = query.Trim().ToLowerInvariant();
        if (term.Length == 0)
            throw new ApiException(400, "Enter a search query.");

        var matchingUsers = visibility.Users(viewerId)
            .Where(user => user.UserName!.ToLower().Contains(term) || user.DisplayName.ToLower().Contains(term))
            .OrderBy(user => user.NormalizedUserName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1);
        var matches = await ProjectProfiles(matchingUsers, viewerId).ToListAsync(cancellationToken);
        return new PageResponse<ProfileResponse>(matches.Take(pageSize).ToArray(), page, pageSize, matches.Count > pageSize);
    }

    public async Task<AccountResponse> UpdateAvatarAsync(Guid id, IFormFile image, CancellationToken cancellationToken)
    {
        var user = await FindActiveAsync(id);
        var previous = user.AvatarUrl;
        var url = await avatars.SaveAsync(image, cancellationToken);
        try
        {
            user.AvatarUrl = url;
            IdentityErrors.EnsureSuccess(await users.UpdateAsync(user));
        }
        catch
        {
            DeleteAvatar(url);
            throw;
        }
        DeleteAvatar(previous);
        return AccountResponse.From(user);
    }

    private async Task<AppUser> FindActiveAsync(Guid id)
    {
        var user = await users.FindByIdAsync(id.ToString());
        return user is { IsActive: true } ? user : throw new ApiException(404, "User not found.");
    }

    private IQueryable<ProfileResponse> ProjectProfiles(IQueryable<AppUser> profiles, Guid viewerId)
    {
        var visibleUsers = visibility.Users(viewerId).Select(user => user.Id);
        return profiles.Select(user => new ProfileResponse(user.Id, user.UserName!, user.DisplayName, user.Bio, user.AvatarUrl, user.CreatedAt,
            db.Follows.Count(follow => follow.FolloweeId == user.Id && visibleUsers.Contains(follow.FollowerId)),
            db.Follows.Count(follow => follow.FollowerId == user.Id && visibleUsers.Contains(follow.FolloweeId)),
            db.Follows.Any(follow => follow.FollowerId == viewerId && follow.FolloweeId == user.Id)));
    }

    private void DeleteAvatar(string? url)
    {
        try
        {
            avatars.Delete(url);
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "Could not delete old avatar {AvatarUrl}", url);
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(exception, "Could not delete old avatar {AvatarUrl}", url);
        }
    }
}
