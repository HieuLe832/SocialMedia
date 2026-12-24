using Microsoft.AspNetCore.Identity;
using SocialMedia.Api.Domain;
using SocialMedia.Application.Auth;

namespace SocialMedia.Infrastructure.Identity;

internal sealed class IdentityModeratorProvisioning(UserManager<AppUser> users, RoleManager<IdentityRole<Guid>> roles) : IModeratorProvisioning
{
    public async Task GrantAsync(string username)
    {
        var user = await users.FindByNameAsync(username);
        if (user is not { IsActive: true })
            throw new InvalidOperationException("An active registered account is required.");
        if (!await roles.RoleExistsAsync("Moderator"))
            IdentityErrors.EnsureSuccess(await roles.CreateAsync(new IdentityRole<Guid>("Moderator")));
        if (!await users.IsInRoleAsync(user, "Moderator"))
            IdentityErrors.EnsureSuccess(await users.AddToRoleAsync(user, "Moderator"));
    }
}
