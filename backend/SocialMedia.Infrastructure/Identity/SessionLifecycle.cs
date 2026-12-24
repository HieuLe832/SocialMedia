using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Application;
using SocialMedia.Application.Auth;

namespace SocialMedia.Infrastructure.Identity;

internal sealed class SessionLifecycle(AppDbContext db, UserManager<AppUser> users, TokenService tokens, TimeProvider time, ILogger<SessionLifecycle> logger) : ISessionLifecycle
{
    public async Task<TokenPair> RefreshAsync(string token, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionLifecycle.RefreshAsync");
        var now = time.GetUtcNow();
        var hash = TokenService.HashRefreshToken(token);
        var session = await db.Sessions.AsNoTracking().Include(item => item.User).ActiveSessions(now)
            .SingleOrDefaultAsync(item => item.RefreshTokenHash == hash, cancellationToken);
        if (session is null)
            throw new UseCaseException(ErrorKind.Unauthorized, "Invalid or expired refresh token.");

        var newToken = TokenService.GenerateRefreshToken();
        var newHash = TokenService.HashRefreshToken(newToken);
        var pair = await tokens.CreateAsync(session.User, session.Id, newToken, session.ExpiresAt);

        // The previous hash must still be current, so two simultaneous refreshes cannot both succeed.
        var changed = await db.Sessions.ActiveSessions(now).Where(item => item.Id == session.Id && item.RefreshTokenHash == hash)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RefreshTokenHash, newHash), cancellationToken);
        if (changed == 0)
            throw new UseCaseException(ErrorKind.Unauthorized, "Invalid or expired refresh token.");

        return pair;
    }

    public async Task LogoutAsync(string? token, Guid? sessionId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionLifecycle.LogoutAsync");
        var hash = token is null ? null : TokenService.HashRefreshToken(token);
        var now = time.GetUtcNow();
        var changed = await db.Sessions.Where(item => item.RevokedAt == null &&
                (item.RefreshTokenHash == hash || item.Id == sessionId))
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, now), cancellationToken);
        if (changed > 0) logger.LogInformation("SessionRevoked {Operation} {Count}", "logout", changed);
    }

    public async Task<IReadOnlyList<SessionResult>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionLifecycle.ListSessionsAsync");
        var now = time.GetUtcNow();
        return await db.Sessions.AsNoTracking()
            .Where(item => item.UserId == userId && item.RevokedAt == null && item.ExpiresAt > now && item.SecurityStamp == item.User.SecurityStamp)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new SessionResult(item.Id, item.CreatedAt, item.ExpiresAt, item.Id == currentSessionId))
            .ToListAsync(cancellationToken);
    }

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionLifecycle.RevokeSessionAsync");
        var now = time.GetUtcNow();
        var changed = await db.Sessions.Where(item => item.UserId == userId && item.Id == sessionId && item.RevokedAt == null && item.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, now), cancellationToken);
        if (changed == 0)
            throw new UseCaseException(ErrorKind.NotFound, "Active session not found.");
        logger.LogInformation("SessionRevoked {Operation} {Count}", "revoke", changed);
    }

    public async Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionLifecycle.ChangePasswordAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString()) ?? throw new UseCaseException(ErrorKind.NotFound, "Account not found.");
        IdentityErrors.EnsureSuccess(await users.ChangePasswordAsync(user, currentPassword, newPassword));
        var now = time.GetUtcNow();
        var changed = await db.Sessions.Where(item => item.UserId == userId && item.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (changed > 0) logger.LogInformation("SessionRevoked {Operation} {Count}", "password-change", changed);
    }
}
