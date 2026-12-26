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
    public const int MaxCatalogCodeLength = 14;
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

    private const int LastLegacyAccessory = 40;
    private const int LegacyPartCount = 5;

    // Keep these counts in catalog order, in sync with frontend/src/components/avatar-catalog.ts.
    private static readonly int[] CatalogCounts = [29, 29, 21, 29, 21, 53];

    private static bool IsCatalogCode(string code)
    {
        if (code.Length == MaxCatalogCodeLength && code.StartsWith("v2", StringComparison.Ordinal))
        {
            var requiresExpandedCode = false;
            for (var index = 0; index < CatalogCounts.Length; index++)
            {
                var id = ReadCatalogId(code.AsSpan(2 + index * 2, 2));
                if (id < 0 || id >= CatalogCounts[index])
                    return false;

                if (index == CatalogCounts.Length - 1 ? id > LastLegacyAccessory : id >= LegacyPartCount)
                    requiresExpandedCode = true;
            }
            return requiresExpandedCode;
        }

        if (code.Length is not (6 or 7) || code[..5].Any(part => part is < '0' or > '4'))
            return false;

        var accessory = ReadCatalogId(code.AsSpan(5));
        return code.Length == 6
            ? accessory is >= 0 and < LegacyPartCount
            : accessory is >= LegacyPartCount and <= LastLegacyAccessory;
    }

    private static int ReadCatalogId(ReadOnlySpan<char> digits)
    {
        var id = 0;
        foreach (var digit in digits)
        {
            if (digit is < '0' or > '9')
                return -1;
            id = id * 10 + digit - '0';
        }
        return id;
    }
}
