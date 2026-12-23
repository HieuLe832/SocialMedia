using Microsoft.AspNetCore.Identity;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Moderation;

public static class ModeratorProvisioning
{
    public static async Task GrantAsync(IServiceProvider services, string username)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var user = await users.FindByNameAsync(username);
        if (user is not { IsActive: true })
            throw new InvalidOperationException("An active registered account is required.");
        if (!await roles.RoleExistsAsync("Moderator"))
            IdentityErrors.EnsureSuccess(await roles.CreateAsync(new IdentityRole<Guid>("Moderator")));
        if (!await users.IsInRoleAsync(user, "Moderator"))
            IdentityErrors.EnsureSuccess(await users.AddToRoleAsync(user, "Moderator"));
    }
}
