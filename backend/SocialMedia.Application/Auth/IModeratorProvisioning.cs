namespace SocialMedia.Application.Auth;

public interface IModeratorProvisioning
{
    Task GrantAsync(string username);
}
