using System.ComponentModel.DataAnnotations;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Auth;

public sealed record RegisterRequest(
    [Required, StringLength(30, MinimumLength = 3), RegularExpression(@"^[A-Za-z0-9_.-]+$")] string Username,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Password,
    [Required, StringLength(80)] string DisplayName);

public sealed record LoginRequest(
    [Required, StringLength(254)] string Login,
    [Required, StringLength(128)] string Password);

public sealed record ChangePasswordRequest(
    [Required, StringLength(128)] string CurrentPassword,
    [Required, StringLength(128, MinimumLength = 8)] string NewPassword);

public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, AccountResponse User);

public sealed record SessionResponse(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool IsCurrent);

internal sealed record TokenPair(AuthResponse Access, string RefreshToken, DateTimeOffset RefreshExpiresAt);
