using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Users;

public sealed class UserService(UserManager<AppUser> users, AvatarStorage avatars, ILogger<UserService> logger)
{
    public async Task<AccountResponse> GetMeAsync(Guid id) => AccountResponse.From(await FindActiveAsync(id));

    public async Task<ProfileResponse> GetProfileAsync(Guid id) => ProfileResponse.From(await FindActiveAsync(id));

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

    public async Task<PageResponse<ProfileResponse>> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var term = query.Trim().ToLowerInvariant();
        if (term.Length == 0)
            throw new ApiException(400, "Enter a search query.");

        var matches = await users.Users.AsNoTracking()
            .Where(user => user.IsActive && (user.UserName!.ToLower().Contains(term) || user.DisplayName.ToLower().Contains(term)))
            .OrderBy(user => user.NormalizedUserName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .ToListAsync(cancellationToken);
        return new PageResponse<ProfileResponse>(matches.Take(pageSize).Select(ProfileResponse.From).ToArray(), page, pageSize, matches.Count > pageSize);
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
