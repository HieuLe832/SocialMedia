namespace SocialMedia.Infrastructure.Identity;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";
    public string Issuer { get; init; } = "SocialMedia.Api";
    public string Audience { get; init; } = "SocialMedia.Client";
    public string SigningKey { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = 15;
    public int RefreshTokenDays { get; init; } = 14;
}
