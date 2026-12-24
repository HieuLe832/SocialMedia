using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Tests.Unit;

public sealed class AvatarStorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), $"socialmedia-avatar-{Guid.NewGuid():N}");

    private AvatarStorage Storage => new(new TestEnvironment { ContentRootPath = root });

    [Theory]
    [InlineData("89504E470D0A1A0A00000000", ".png")]
    [InlineData("FFD8FF000000000000000000", ".jpg")]
    [InlineData("524946460000000057454250", ".webp")]
    public async Task Recognized_file_signatures_determine_extension_and_preserve_bytes(string header, string extension)
    {
        var bytes = Convert.FromHexString(header).Concat(Encoding.UTF8.GetBytes("payload")).ToArray();
        using var stream = new MemoryStream(bytes);
        var image = new FormFile(stream, 0, bytes.Length, "image", "../../untrusted.exe");
        var storage = Storage;
        var first = await storage.SaveAsync(image, default);
        var second = await storage.SaveAsync(image, default);
        Assert.StartsWith(AvatarStorage.UrlPrefix, first);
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
        var image = new FormFile(stream, 0, length, "image", "fake.png");
        var error = await Assert.ThrowsAsync<ApiException>(() => Storage.SaveAsync(image, default));
        Assert.Equal(400, error.StatusCode);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task Valid_image_at_size_limit_is_accepted_and_delete_cannot_escape_directory()
    {
        var data = new byte[AvatarStorage.MaxFileSize];
        Convert.FromHexString("89504E470D0A1A0A00000000").CopyTo(data, 0);
        using var stream = new MemoryStream(data);
        var url = await Storage.SaveAsync(new FormFile(stream, 0, data.Length, "image", "avatar.png"), default);
        var avatar = Path.Combine(root, "uploads", "avatars", Path.GetFileName(url));
        Assert.Equal(AvatarStorage.MaxFileSize, new FileInfo(avatar).Length);
        var outside = Path.Combine(root, "uploads", "outside.txt");
        await File.WriteAllTextAsync(outside, "keep");
        Storage.Delete(AvatarStorage.UrlPrefix + "../outside.txt");
        Storage.Delete("/other/outside.txt");
        Storage.Delete(null);
        Assert.True(File.Exists(outside));
        Assert.True(File.Exists(avatar));
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "SocialMedia.Tests";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
