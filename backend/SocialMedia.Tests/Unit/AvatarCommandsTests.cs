using SocialMedia.Application.Users;

namespace SocialMedia.Tests.Unit;

public sealed class AvatarCommandsTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deletes_only_the_file_that_is_no_longer_referenced(bool succeeds)
    {
        var account = new AccountResult(Guid.NewGuid(), "alice", "alice@example.test", "Alice", "", "/uploads/avatars/old.png", DateTimeOffset.UnixEpoch);
        var accounts = new Accounts(account, succeeds);
        var storage = new Storage();
        var commands = new AvatarCommands(accounts, storage);
        using var image = new MemoryStream(new byte[12]);
        if (succeeds)
        {
            var result = await commands.UpdateAsync(account.Id, image, image.Length, default);
            Assert.Equal(Storage.NewUrl, result.AvatarUrl);
            Assert.Equal(new[] { account.AvatarUrl }, storage.Deleted);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => commands.UpdateAsync(account.Id, image, image.Length, default));
            Assert.Equal(new[] { Storage.NewUrl }, storage.Deleted);
        }
        Assert.Equal("version", accounts.ExpectedVersion);
    }

    private sealed class Accounts(AccountResult account, bool succeeds) : IUserAccountStore
    {
        public string? ExpectedVersion { get; private set; }
        public Task<AccountSnapshot> GetActiveAsync(Guid id) => Task.FromResult(new AccountSnapshot(account, "version"));
        public Task<AccountResult> UpdateProfileAsync(Guid id, string? version, string? displayName, string? bio) => throw new NotSupportedException();
        public Task<AccountResult> SetAvatarAsync(Guid id, string? version, string url)
        {
            ExpectedVersion = version;
            return succeeds ? Task.FromResult(account with { AvatarUrl = url }) : throw new InvalidOperationException("Update failed.");
        }
    }

    private sealed class Storage : IAvatarStorage
    {
        public const string NewUrl = "/uploads/avatars/new.png";
        public List<string?> Deleted { get; } = [];
        public Task<string> SaveAsync(Stream image, long length, CancellationToken cancellationToken, string? catalog = null) => Task.FromResult(NewUrl);
        public void Delete(string? url) => Deleted.Add(url);
    }
}
