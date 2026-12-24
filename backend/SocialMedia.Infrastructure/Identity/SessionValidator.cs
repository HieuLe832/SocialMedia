using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Application.Auth;

namespace SocialMedia.Infrastructure.Identity;

internal static class SessionQueries
{
    public static IQueryable<AuthSession> ActiveSessions(this IQueryable<AuthSession> sessions, DateTimeOffset now) =>
        sessions.Where(session => session.RevokedAt == null && session.ExpiresAt > now && session.User.IsActive
            && session.SecurityStamp == session.User.SecurityStamp);
}

internal sealed class SessionValidator(AppDbContext db) : ISessionValidator
{
    public Task<bool> IsActiveAsync(Guid userId, Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("SessionValidator.IsActiveAsync");
        return db.Sessions.ActiveSessions(now).AnyAsync(session => session.Id == sessionId && session.UserId == userId, cancellationToken);
    }
}
