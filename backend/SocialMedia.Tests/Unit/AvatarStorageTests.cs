using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SocialMedia.Application;
using SocialMedia.Application.Users;
using SocialMedia.Infrastructure.Storage;

namespace SocialMedia.Tests.Unit;

public sealed class AvatarStorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), $"socialmedia-avatar-{Guid.NewGuid():N}");

    private AvatarStorage Storage => new(Path.Combine(root, "uploads", "avatars"), NullLogger<AvatarStorage>.Instance);

    [Theory]
    [InlineData("89504E470D0A1A0A00000000", ".png")]
    [InlineData("FFD8FF000000000000000000", ".jpg")]
    [InlineData("524946460000000057454250", ".webp")]
    public async Task Recognized_file_signatures_determine_extension_and_preserve_bytes(string header, string extension)
    {
        var bytes = Convert.FromHexString(header).Concat(Encoding.UTF8.GetBytes("payload")).ToArray();
        using var stream = new MemoryStream(bytes);
        var storage = Storage;
        var first = await storage.SaveAsync(stream, bytes.Length, default);
        stream.Position = 0;
        var second = await storage.SaveAsync(stream, bytes.Length, default);
        Assert.StartsWith(AvatarCommands.UrlPrefix, first);
        Assert.EndsWith(extension, first);
        Assert.NotEqual(first, second);
        var path = Path.Combine(root, "uploads", "avatars", Path.GetFileName(first));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
        storage.Delete(first);
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(2097153)]
    public async Task Short_unsupported_and_oversized_uploads_are_rejected_without_creating_files(int length)
    {
        using var stream = new MemoryStream(new byte[length]);
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Storage.SaveAsync(stream, length, default));
        Assert.Equal(ErrorKind.Validation, error.Kind);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task Valid_image_at_size_limit_is_accepted_and_delete_cannot_escape_directory()
    {
        var data = new byte[AvatarCommands.MaxFileSize];
        Convert.FromHexString("89504E470D0A1A0A00000000").CopyTo(data, 0);
        using var stream = new MemoryStream(data);
        var url = await Storage.SaveAsync(stream, data.Length, default);
        var avatar = Path.Combine(root, "uploads", "avatars", Path.GetFileName(url));
        Assert.Equal(AvatarCommands.MaxFileSize, new FileInfo(avatar).Length);
        var outside = Path.Combine(root, "uploads", "outside.txt");
        await File.WriteAllTextAsync(outside, "keep");
        Storage.Delete(AvatarCommands.UrlPrefix + "../outside.txt");
        Storage.Delete("/other/outside.txt");
        Storage.Delete(null);
        Assert.True(File.Exists(outside));
        Assert.True(File.Exists(avatar));
    }

    [Fact]
    public async Task Stream_length_cannot_bypass_the_size_limit()
    {
        var data = new byte[AvatarCommands.MaxFileSize + 1];
        Convert.FromHexString("89504E470D0A1A0A00000000").CopyTo(data, 0);
        using var image = new MemoryStream(data);
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Storage.SaveAsync(image, 12, default));
        Assert.Equal(ErrorKind.Validation, error.Kind);
        if (Directory.Exists(root))
            Assert.Empty(Directory.GetFiles(Path.Combine(root, "uploads", "avatars")));
    }

    [Fact]
    public async Task Failed_copy_removes_the_partially_written_avatar()
    {
        using var image = new FailingCopyStream(Convert.FromHexString("89504E470D0A1A0A00000000"));
        await Assert.ThrowsAsync<IOException>(() => Storage.SaveAsync(image, 16, default));
        Assert.Empty(Directory.GetFiles(Path.Combine(root, "uploads", "avatars")));
    }

    [Fact]
    public void Cleanup_io_failure_does_not_escape_storage_boundary()
    {
        var directory = Path.Combine(root, "uploads", "avatars", "old.png");
        Directory.CreateDirectory(directory);
        Storage.Delete(AvatarCommands.UrlPrefix + "old.png");
        Assert.True(Directory.Exists(directory));
    }

    private sealed class FailingCopyStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (Position >= 12)
                throw new IOException("Fixture read failure during copy.");
            return base.ReadAsync(buffer, cancellationToken);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

}
