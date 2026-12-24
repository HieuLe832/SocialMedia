using Microsoft.Extensions.Logging;
using SocialMedia.Application;
using SocialMedia.Application.Users;

namespace SocialMedia.Infrastructure.Storage;

internal sealed class AvatarStorage(string directory, ILogger<AvatarStorage> logger) : IAvatarStorage
{
    public async Task<string> SaveAsync(Stream input, long length, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("AvatarStorage.SaveAsync");
        if (length is < 12 or > AvatarCommands.MaxFileSize)
            throw InvalidSize();

        var header = new byte[12];
        try
        {
            await input.ReadExactlyAsync(header, cancellationToken);
        }
        catch (EndOfStreamException)
        {
            throw InvalidSize();
        }
        var extension = DetectExtension(header);
        if (extension is null)
            throw new UseCaseException(ErrorKind.Validation, "Unsupported image format. Use JPEG, PNG or WebP.");

        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(directory, name);
        var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        try
        {
            await using (output)
            {
                await output.WriteAsync(header, cancellationToken);
                var remaining = length - header.Length;
                var buffer = new byte[81920];
                while (remaining > 0)
                {
                    var read = await input.ReadAsync(buffer.AsMemory(0, (int)Math.Min(remaining, buffer.Length)), cancellationToken);
                    if (read == 0)
                        throw InvalidSize();
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    remaining -= read;
                }
                if (await input.ReadAsync(buffer.AsMemory(0, 1), cancellationToken) != 0)
                    throw InvalidSize();
            }
        }
        catch
        {
            Delete(AvatarCommands.UrlPrefix + name);
            throw;
        }
        return AvatarCommands.UrlPrefix + name;
    }

    public void Delete(string? url)
    {
        using var layerActivity = LayerActivity.Start("AvatarStorage.Delete");
        if (url is null || !url.StartsWith(AvatarCommands.UrlPrefix, StringComparison.Ordinal))
            return;

        var name = url[AvatarCommands.UrlPrefix.Length..];
        if (Path.GetFileName(name) == name)
        {
            try
            {
                File.Delete(Path.Combine(directory, name));
            }
            catch (IOException exception)
            {
                logger.LogWarning("AvatarCleanupFailed {ErrorType}", exception.GetType().Name);
            }
            catch (UnauthorizedAccessException exception)
            {
                logger.LogWarning("AvatarCleanupFailed {ErrorType}", exception.GetType().Name);
            }
        }
    }

    private static UseCaseException InvalidSize() =>
        new(ErrorKind.Validation, "Avatar must be a JPEG, PNG or WebP image of at most 2 MB.");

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
