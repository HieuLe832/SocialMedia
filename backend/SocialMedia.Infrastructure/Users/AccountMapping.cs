using SocialMedia.Api.Domain;
using SocialMedia.Application.Users;

namespace SocialMedia.Infrastructure.Users;

internal static class AccountMapping
{
    public static AccountResult ToAccount(this AppUser user) =>
        new(user.Id, user.UserName!, user.Email!, user.DisplayName, user.Bio, user.AvatarUrl, user.CreatedAt);
}
