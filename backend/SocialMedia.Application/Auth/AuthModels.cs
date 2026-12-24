using SocialMedia.Application.Users;

namespace SocialMedia.Application.Auth;

public sealed record AuthResult(string AccessToken, DateTimeOffset AccessTokenExpiresAt, AccountResult User);
public sealed record SessionResult(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool IsCurrent);
public sealed record TokenPair(AuthResult Access, string RefreshToken, DateTimeOffset RefreshExpiresAt);
