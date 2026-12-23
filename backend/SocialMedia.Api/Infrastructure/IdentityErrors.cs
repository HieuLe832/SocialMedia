using Microsoft.AspNetCore.Identity;

namespace SocialMedia.Api.Infrastructure;

public static class IdentityErrors
{
    public static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = result.Errors.ToArray();
        var conflict = errors.Any(error => error.Code is "DuplicateUserName" or "DuplicateEmail" or "ConcurrencyFailure");
        throw new ApiException(conflict ? 409 : 400, string.Join(" ", errors.Select(error => error.Description)));
    }
}
