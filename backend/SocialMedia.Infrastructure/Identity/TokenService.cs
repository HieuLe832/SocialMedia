using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SocialMedia.Api.Domain;
using SocialMedia.Application.Auth;
using SocialMedia.Infrastructure.Users;

namespace SocialMedia.Infrastructure.Identity;

internal sealed class TokenService(IOptions<AuthOptions> options, UserManager<AppUser> users, TimeProvider time)
{
    private readonly AuthOptions settings = options.Value;

    internal async Task<TokenPair> CreateAsync(AppUser user, Guid sessionId, string refreshToken, DateTimeOffset refreshExpiresAt)
    {
        var now = time.GetUtcNow();
        var expiry = now.AddMinutes(settings.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("sid", sessionId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        foreach (var role in await users.GetRolesAsync(user))
            claims.Add(new Claim("role", role));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var jwt = new JwtSecurityToken(settings.Issuer, settings.Audience, claims,
            now.UtcDateTime, expiry.UtcDateTime,
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var access = new AuthResult(new JwtSecurityTokenHandler().WriteToken(jwt), expiry, user.ToAccount());
        return new TokenPair(access, refreshToken, refreshExpiresAt);
    }

    public static string GenerateRefreshToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public static string HashRefreshToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
