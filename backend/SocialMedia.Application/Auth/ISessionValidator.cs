namespace SocialMedia.Application.Auth;

public interface ISessionValidator
{
    Task<bool> IsActiveAsync(Guid userId, Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken);
}
