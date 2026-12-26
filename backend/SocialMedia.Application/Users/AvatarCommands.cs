namespace SocialMedia.Application.Users;

public interface IAvatarStorage
{
    Task<string> SaveAsync(Stream image, long length, CancellationToken cancellationToken, string? catalog = null);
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

    public async Task<AccountResult> UpdateAsync(Guid id, Stream image, long length, CancellationToken cancellationToken, string? catalog = null)
    {
        using var layerActivity = LayerActivity.Start("AvatarCommands.UpdateAsync");
        if (catalog is not null && !IsCatalogCode(catalog))
            throw new UseCaseException(ErrorKind.Validation, "Invalid avatar catalog selection.");
        var snapshot = await accounts.GetActiveAsync(id);
        var url = await storage.SaveAsync(image, length, cancellationToken, catalog);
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

    private static bool IsCatalogCode(string code)
    {
        if (code.Length is not (6 or 7) || code[..5].Any(part => part is < '0' or > '4'))
            return false;
        if (code.Length == 6)
            return code[5] is >= '0' and <= '4';

        // Expanded accessory IDs are two ASCII digits. Keep the range in sync with avatar-accessories.ts.
        if (code[5] is < '0' or > '9' || code[6] is < '0' or > '9')
            return false;
        var accessory = (code[5] - '0') * 10 + (code[6] - '0');
        return accessory is >= 5 and <= 40;
    }
}
