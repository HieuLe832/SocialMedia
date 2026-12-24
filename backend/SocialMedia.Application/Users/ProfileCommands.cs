namespace SocialMedia.Application.Users;

public sealed class ProfileCommands(IUserAccountStore accounts)
{
    public async Task<AccountResult> GetMeAsync(Guid id)
    {
        using var layerActivity = LayerActivity.Start("ProfileCommands.GetMeAsync");
        return (await accounts.GetActiveAsync(id)).Account;
    }

    public async Task<AccountResult> UpdateAsync(Guid id, UpdateProfileInput input)
    {
        using var layerActivity = LayerActivity.Start("ProfileCommands.UpdateAsync");
        var snapshot = await accounts.GetActiveAsync(id);
        var name = input.DisplayName?.Trim();
        if (name is { Length: 0 })
            throw new UseCaseException(ErrorKind.Validation, "Display name cannot be empty.");
        if (input.DisplayName?.Length > 80 || input.Bio?.Length > 500)
            throw new UseCaseException(ErrorKind.Validation, "Profile text exceeds its length limit.");
        return await accounts.UpdateProfileAsync(id, snapshot.Version, name, input.Bio?.Trim());
    }
}
