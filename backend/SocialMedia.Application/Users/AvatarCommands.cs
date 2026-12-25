namespace SocialMedia.Application.Users;

public interface IAvatarStorage
{
    Task<string> SaveAsync(Stream image, long length, CancellationToken cancellationToken);
    // Best-effort deletion of an owned file; storage reports expected I/O failures.
    void Delete(string? url);
}

public sealed class AvatarCommands(IUserAccountStore accounts, IAvatarStorage storage)
{
    public const long MaxFileSize = 2 * 1024 * 1024;
    public const string UrlPrefix = "/uploads/avatars/";
    public const string SkinUrlPrefix = "/uploads/avatar-skins/";

    public async Task<AccountResult> SetSkinAsync(Guid id, string skin)
    {
        using var layerActivity = LayerActivity.Start("AvatarCommands.SetSkinAsync");
        if (skin is not ("sunny" or "skater" or "gamer" or "explorer" or "robot" or "astronaut" or "forest" or "street"))
            throw new UseCaseException(ErrorKind.Validation, "Unknown avatar skin.");

        var snapshot = await accounts.GetActiveAsync(id);
        var url = SkinUrlPrefix + skin + ".webp";
        if (snapshot.Account.AvatarUrl == url)
            return snapshot.Account;

        var result = await accounts.SetAvatarAsync(id, snapshot.Version, url);
        storage.Delete(snapshot.Account.AvatarUrl);
        return result;
    }

    public async Task<AccountResult> UpdateAsync(Guid id, Stream image, long length, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("AvatarCommands.UpdateAsync");
        var snapshot = await accounts.GetActiveAsync(id);
        var url = await storage.SaveAsync(image, length, cancellationToken);
        AccountResult result;
        try
        {
            result = await accounts.SetAvatarAsync(id, snapshot.Version, url);
        }
        catch
        {
            storage.Delete(url);
            throw;
        }
        storage.Delete(snapshot.Account.AvatarUrl);
        return result;
    }
}
