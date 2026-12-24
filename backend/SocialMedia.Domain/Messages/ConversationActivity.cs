namespace SocialMedia.Domain.Messages;

public static class ConversationActivity
{
    public static DateTimeOffset Advance(DateTimeOffset previous, DateTimeOffset now)
    {
        using var layerActivity = LayerActivity.Start("ConversationActivity.Advance");
        return now > previous ? now : previous;
    }
}
