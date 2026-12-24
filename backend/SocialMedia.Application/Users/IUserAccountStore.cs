namespace SocialMedia.Application.Users;

public sealed record AccountSnapshot(AccountResult Account, string? Version);

public interface IUserAccountStore
{
    Task<AccountSnapshot> GetActiveAsync(Guid id);
    Task<AccountResult> UpdateProfileAsync(Guid id, string? version, string? displayName, string? bio);
    Task<AccountResult> SetAvatarAsync(Guid id, string? version, string url);
}
