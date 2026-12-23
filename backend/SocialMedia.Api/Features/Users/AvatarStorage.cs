using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Users;

public sealed class AvatarStorage(IWebHostEnvironment environment)
{
    public const long MaxFileSize = 2 * 1024 * 1024;
    public const string UrlPrefix = "/uploads/avatars/";
    public static string DirectoryPath(IWebHostEnvironment environment) => Path.Combine(environment.ContentRootPath, "uploads", "avatars");

    public async Task<string> SaveAsync(IFormFile image, CancellationToken cancellationToken)
    {
        if (image.Length is < 12 or > MaxFileSize)
            throw new ApiException(400, "Avatar must be a JPEG, PNG or WebP image of at most 2 MB.");

        await using var input = image.OpenReadStream();
        var header = new byte[12];
        await input.ReadExactlyAsync(header, cancellationToken);
        var extension = DetectExtension(header);
        if (extension is null)
            throw new ApiException(400, "Unsupported image format. Use JPEG, PNG or WebP.");

        var directory = DirectoryPath(environment);
        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(directory, name);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await output.WriteAsync(header, cancellationToken);
            await input.CopyToAsync(output, cancellationToken);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
        return UrlPrefix + name;
    }

    public void Delete(string? url)
    {
        if (url is null || !url.StartsWith(UrlPrefix, StringComparison.Ordinal))
            return;

        var name = url[UrlPrefix.Length..];
        if (Path.GetFileName(name) == name)
            File.Delete(Path.Combine(DirectoryPath(environment), name));
    }

    private static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return ".png";
        if (header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff)
            return ".jpg";
        if (header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }
}
