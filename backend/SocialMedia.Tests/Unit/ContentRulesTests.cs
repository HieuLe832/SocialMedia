using SocialMedia.Domain.Content;

namespace SocialMedia.Tests.Unit;

public sealed class ContentRulesTests
{
    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("hello\0", false)]
    [InlineData("  hi  ", true)]
    public void Content_is_validated_before_normalization(string value, bool expected)
    {
        Assert.Equal(expected, ContentRules.TryNormalize(value, ContentRules.PostLimit, out var normalized));
        if (expected)
            Assert.Equal(value.Trim(), normalized);
    }

    [Theory]
    [InlineData(3000)]
    [InlineData(1000)]
    [InlineData(2000)]
    public void Limits_apply_to_original_content(int limit)
    {
        Assert.True(ContentRules.TryNormalize(new string('x', limit), limit, out _));
        Assert.False(ContentRules.TryNormalize(new string('x', limit) + " ", limit, out _));
    }
}
