using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Application;
using SocialMedia.Application.Auth;
using SocialMedia.Application.Users;
using SocialMedia.Infrastructure.Users;

namespace SocialMedia.Infrastructure.Identity;

internal sealed class IdentityAuthentication(AppDbContext db, UserManager<AppUser> users, SignInManager<AppUser> signIn, TokenService tokens, IOptions<AuthOptions> options, TimeProvider time) : IAuthenticationStore
{
    public async Task<AccountResult> RegisterAsync(Guid id, string username, string email, string password, string displayName, DateTimeOffset now)
    {
        using var layerActivity = LayerActivity.Start("IdentityAuthentication.RegisterAsync");
        var user = new AppUser
        {
            Id = id,
            UserName = username,
            Email = email,
            DisplayName = displayName,
            CreatedAt = now
        };
        try
        {
            IdentityErrors.EnsureSuccess(await users.CreateAsync(user, password));
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new UseCaseException(ErrorKind.Conflict, "Username or email is already registered.");
        }
        return user.ToAccount();
    }

    public async Task<TokenPair> LoginAsync(string login, string password, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("IdentityAuthentication.LoginAsync");
        var user = await users.FindByNameAsync(login) ?? await users.FindByEmailAsync(login);
        if (user is null || !user.IsActive)
            throw new UseCaseException(ErrorKind.Unauthorized, "Invalid login or password.");

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
            throw new UseCaseException(result.IsLockedOut ? ErrorKind.Locked : ErrorKind.Unauthorized, result.IsLockedOut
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
}
