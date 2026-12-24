using Microsoft.AspNetCore.Identity;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Identity;
using SocialMedia.Application;
using SocialMedia.Application.Users;

namespace SocialMedia.Infrastructure.Users;

internal sealed class IdentityAccountStore(UserManager<AppUser> users) : IUserAccountStore
{
    public async Task<AccountSnapshot> GetActiveAsync(Guid id)
    {
        using var layerActivity = LayerActivity.Start("IdentityAccountStore.GetActiveAsync");
        var user = await FindActiveAsync(id);
        return new(user.ToAccount(), user.ConcurrencyStamp);
    }

    public async Task<AccountResult> UpdateProfileAsync(Guid id, string? version, string? displayName, string? bio)
    {
        using var layerActivity = LayerActivity.Start("IdentityAccountStore.UpdateProfileAsync");
        var user = await FindVersionAsync(id, version);
        if (displayName is not null)
            user.DisplayName = displayName;
        if (bio is not null)
            user.Bio = bio;
        IdentityErrors.EnsureSuccess(await users.UpdateAsync(user));
        return user.ToAccount();
    }

    public async Task<AccountResult> SetAvatarAsync(Guid id, string? version, string url)
    {
        using var layerActivity = LayerActivity.Start("IdentityAccountStore.SetAvatarAsync");
        var user = await FindVersionAsync(id, version);
        user.AvatarUrl = url;
        IdentityErrors.EnsureSuccess(await users.UpdateAsync(user));
        return user.ToAccount();
    }

    private async Task<AppUser> FindActiveAsync(Guid id)
    {
        var user = await users.FindByIdAsync(id.ToString());
        return user is { IsActive: true } ? user : throw new UseCaseException(ErrorKind.NotFound, "User not found.");
    }

    private async Task<AppUser> FindVersionAsync(Guid id, string? version)
    {
        var user = await FindActiveAsync(id);
        if (user.ConcurrencyStamp != version)
            IdentityErrors.EnsureSuccess(IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure()));
        return user;
    }
}
