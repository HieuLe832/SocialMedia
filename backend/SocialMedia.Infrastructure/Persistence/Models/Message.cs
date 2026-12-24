using SocialMedia.Domain.Content;

namespace SocialMedia.Api.Domain;

public sealed class Message
{
    public const int MaxContentLength = ContentRules.MessageLimit;

    public Guid Id { get; set; }
    public long Sequence { get; set; }
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public Guid SenderId { get; set; }
    public AppUser Sender { get; set; } = null!;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
