namespace SocialMedia.Api.Domain;

public sealed class ConversationReadState
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public long LastReadSequence { get; set; }
}
