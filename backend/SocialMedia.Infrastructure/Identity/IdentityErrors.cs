using Microsoft.AspNetCore.Identity;
using SocialMedia.Application;

namespace SocialMedia.Infrastructure.Identity;

internal static class IdentityErrors
{
    public static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = result.Errors.ToArray();
        var conflict = errors.Any(error => error.Code is "DuplicateUserName" or "DuplicateEmail" or "ConcurrencyFailure");
        throw new UseCaseException(conflict ? ErrorKind.Conflict : ErrorKind.Validation, string.Join(" ", errors.Select(error => error.Description)));
    }
}
