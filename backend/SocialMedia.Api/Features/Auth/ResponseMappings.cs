using SocialMedia.Application.Auth;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Auth;

internal static class ResponseMappings
{
    public static AuthResponse ToResponse(this AuthResult value) => new(value.AccessToken, value.AccessTokenExpiresAt, value.User.ToResponse());
    public static SessionResponse ToResponse(this SessionResult value) => new(value.Id, value.CreatedAt, value.ExpiresAt, value.IsCurrent);
}
