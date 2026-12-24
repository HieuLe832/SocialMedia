namespace SocialMedia.Api.Domain;

public sealed class Conversation
{
    public Guid Id { get; set; }
    public Guid FirstUserId { get; set; }
    public AppUser FirstUser { get; set; } = null!;
    public Guid SecondUserId { get; set; }
    public AppUser SecondUser { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }
    public ICollection<Message> Messages { get; set; } = [];
    public ICollection<ConversationReadState> ReadStates { get; set; } = [];
}
