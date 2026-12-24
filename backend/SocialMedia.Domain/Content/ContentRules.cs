namespace SocialMedia.Domain.Content;

public static class ContentRules
{
    public const int PostLimit = 3000;
    public const int CommentLimit = 1000;
    public const int MessageLimit = 2000;

    public static bool TryNormalize(string value, int limit, out string normalized)
    {
        using var layerActivity = LayerActivity.Start("ContentRules.TryNormalize");
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value) || value.Length > limit || value.Contains('\0'))
            return false;
        normalized = value.Trim();
        return true;
    }
}
