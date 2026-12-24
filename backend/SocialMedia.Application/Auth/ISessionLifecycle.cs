namespace SocialMedia.Application.Auth;

public interface ISessionLifecycle
{
    Task<TokenPair> RefreshAsync(string token, CancellationToken cancellationToken);
    Task LogoutAsync(string? token, Guid? sessionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SessionResult>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken);
    Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);
}

public sealed class SessionCommands(ISessionLifecycle sessions)
{
    public Task<TokenPair> RefreshAsync(string? token, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionCommands.RefreshAsync");
        if (string.IsNullOrEmpty(token))
            throw new UseCaseException(ErrorKind.Unauthorized, "Invalid or expired refresh token.");
        return sessions.RefreshAsync(token, cancellationToken);
    }

    public Task LogoutAsync(string? token, Guid? sessionId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionCommands.LogoutAsync");
        return string.IsNullOrEmpty(token) && sessionId is null ? Task.CompletedTask : sessions.LogoutAsync(token, sessionId, cancellationToken);
    }
}
