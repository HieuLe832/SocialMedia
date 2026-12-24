namespace SocialMedia.Domain.Messages;

public static class ConversationActivity
{
    public static DateTimeOffset Advance(DateTimeOffset previous, DateTimeOffset now) => now > previous ? now : previous;
}
