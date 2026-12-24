using SocialMedia.Domain.Messages;

namespace SocialMedia.Tests.Unit;

public sealed class ConversationActivityTests
{
    [Fact]
    public void Activity_does_not_move_backwards_with_clock_changes()
    {
        var previous = DateTimeOffset.UnixEpoch.AddDays(1);
        Assert.Equal(previous, ConversationActivity.Advance(previous, previous.AddSeconds(-1)));
        Assert.Equal(previous, ConversationActivity.Advance(previous, previous));
        Assert.Equal(previous.AddSeconds(1), ConversationActivity.Advance(previous, previous.AddSeconds(1)));
    }
}
