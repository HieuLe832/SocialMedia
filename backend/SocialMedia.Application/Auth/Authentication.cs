using SocialMedia.Application.Users;

namespace SocialMedia.Application.Auth;

public interface IAuthenticationStore
{
    Task<AccountResult> RegisterAsync(Guid id, string username, string email, string password, string displayName, DateTimeOffset now);
    Task<TokenPair> LoginAsync(string login, string password, CancellationToken cancellationToken);
}

public sealed class Authentication(IAuthenticationStore accounts, TimeProvider time)
{
    public Task<AccountResult> RegisterAsync(string username, string email, string password, string displayName)
    {
        using var layerActivity = LayerActivity.Start("Authentication.RegisterAsync");
        return accounts.RegisterAsync(Guid.NewGuid(), username, email, password, displayName.Trim(), time.GetUtcNow());
    }

    public Task<TokenPair> LoginAsync(string login, string password, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("Authentication.LoginAsync");
        return accounts.LoginAsync(login.Trim(), password, cancellationToken);
    }
}
