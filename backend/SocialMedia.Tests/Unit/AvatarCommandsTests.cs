using SocialMedia.Application;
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

    [Theory]
    [InlineData("012344", true)]
    [InlineData("0123440", true)]
    [InlineData("0123404", false)]
    [InlineData("0123441", false)]
    [InlineData("../bad", false)]
    [InlineData("v2282820282052", true)]
    [InlineData("v2253321332153", true)]
    [InlineData("v2283828352254", true)]
    [InlineData("v2325440472764", true)]
    [InlineData("v2000000000041", true)]
    [InlineData("v2000000000000", false)]
    [InlineData("v2332820282052", false)]
    [InlineData("v2285520282052", false)]
    [InlineData("v2282841282052", false)]
    [InlineData("v2282820482052", false)]
    [InlineData("v2282820282852", false)]
    [InlineData("v2282820282065", false)]
    [InlineData("v228282028205", false)]
    [InlineData("v22828202820x2", false)]
    public async Task Catalog_accepts_only_supported_codes_before_writing_storage(string code, bool valid)
    {
        var account = new AccountResult(Guid.NewGuid(), "alice", "alice@example.test", "Alice", "", null, DateTimeOffset.UnixEpoch);
        var storage = new Storage();
        var commands = new AvatarCommands(new Accounts(account, true), storage);
        using var image = new MemoryStream(new byte[12]);

        if (valid)
        {
            await commands.UpdateAsync(account.Id, image, image.Length, default, code);
            Assert.Equal(code, storage.SavedCatalog);
        }
        else
        {
            var exception = await Assert.ThrowsAsync<UseCaseException>(() =>
                commands.UpdateAsync(account.Id, image, image.Length, default, code));
            Assert.Equal(ErrorKind.Validation, exception.Kind);
            Assert.Null(storage.SavedCatalog);
        }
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
        public string? SavedCatalog { get; private set; }
        public Task<string> SaveAsync(Stream image, long length, CancellationToken cancellationToken, string? catalog = null)
        {
            SavedCatalog = catalog;
            return Task.FromResult(NewUrl);
        }
        public void Delete(string? url) => Deleted.Add(url);
    }
}
