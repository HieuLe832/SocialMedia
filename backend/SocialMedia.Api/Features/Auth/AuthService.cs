using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Auth;

public sealed class AuthService(
    AppDbContext db,
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    TokenService tokens,
    IOptions<AuthOptions> options,
    TimeProvider time)
{
    public async Task<AccountResponse> RegisterAsync(RegisterRequest request)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Username,
            Email = request.Email,
            DisplayName = request.DisplayName.Trim(),
            CreatedAt = time.GetUtcNow()
        };
        try
        {
            IdentityErrors.EnsureSuccess(await users.CreateAsync(user, request.Password));
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ApiException(409, "Username or email is already registered.");
        }
        return AccountResponse.From(user);
    }

    internal async Task<TokenPair> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByNameAsync(request.Login.Trim()) ?? await users.FindByEmailAsync(request.Login.Trim());
        if (user is null || !user.IsActive)
            throw new ApiException(401, "Invalid login or password.");

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            throw new ApiException(result.IsLockedOut ? 429 : 401, result.IsLockedOut
                ? "Too many attempts. Try again later."
                : "Invalid login or password.");

        var now = time.GetUtcNow();
        var refresh = TokenService.GenerateRefreshToken();
        var session = new AuthSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RefreshTokenHash = TokenService.HashRefreshToken(refresh),
            SecurityStamp = user.SecurityStamp!,
            CreatedAt = now,
            ExpiresAt = now.AddDays(options.Value.RefreshTokenDays)
        };
        db.Sessions.Add(session);
        var pair = await tokens.CreateAsync(user, session.Id, refresh, session.ExpiresAt);
        await db.SaveChangesAsync(cancellationToken);
        return pair;
    }

    internal async Task<TokenPair> RefreshAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token))
            throw new ApiException(401, "Invalid or expired refresh token.");

        var now = time.GetUtcNow();
        var hash = TokenService.HashRefreshToken(token);
        var session = await db.Sessions.AsNoTracking().Include(item => item.User)
            .SingleOrDefaultAsync(item => item.RefreshTokenHash == hash && item.RevokedAt == null
                && item.ExpiresAt > now && item.User.IsActive && item.SecurityStamp == item.User.SecurityStamp, cancellationToken);
        if (session is null)
            throw new ApiException(401, "Invalid or expired refresh token.");

        var newToken = TokenService.GenerateRefreshToken();
        var newHash = TokenService.HashRefreshToken(newToken);
        var pair = await tokens.CreateAsync(session.User, session.Id, newToken, session.ExpiresAt);

        // The previous hash must still be current, so two simultaneous refreshes cannot both succeed.
        var changed = await db.Sessions.Where(item => item.Id == session.Id && item.RefreshTokenHash == hash
                && item.RevokedAt == null && item.ExpiresAt > now && item.User.IsActive && item.SecurityStamp == item.User.SecurityStamp)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RefreshTokenHash, newHash), cancellationToken);
        if (changed == 0)
            throw new ApiException(401, "Invalid or expired refresh token.");

        return pair;
    }

    public async Task LogoutAsync(string? token, Guid? sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token) && sessionId is null)
            return;

        var hash = token is null ? null : TokenService.HashRefreshToken(token);
        var now = time.GetUtcNow();
        await db.Sessions.Where(item => item.RevokedAt == null &&
                (item.RefreshTokenHash == hash || item.Id == sessionId))
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, now), cancellationToken);
    }

    public async Task<IReadOnlyList<SessionResponse>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        return await db.Sessions.AsNoTracking()
            .Where(item => item.UserId == userId && item.RevokedAt == null && item.ExpiresAt > now && item.SecurityStamp == item.User.SecurityStamp)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new SessionResponse(item.Id, item.CreatedAt, item.ExpiresAt, item.Id == currentSessionId))
            .ToListAsync(cancellationToken);
    }

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var changed = await db.Sessions.Where(item => item.UserId == userId && item.Id == sessionId && item.RevokedAt == null && item.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, now), cancellationToken);
        if (changed == 0)
            throw new ApiException(404, "Active session not found.");
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString()) ?? throw new ApiException(404, "Account not found.");
        IdentityErrors.EnsureSuccess(await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword));
        var now = time.GetUtcNow();
        await db.Sessions.Where(item => item.UserId == userId && item.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
