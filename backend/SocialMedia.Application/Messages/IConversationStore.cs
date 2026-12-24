using SocialMedia.Application.Users;

namespace SocialMedia.Application.Messages;

public interface IConversationStore
{
    Task<(ConversationResult Conversation, bool Created)> OpenAsync(Guid viewerId, Guid otherId, CancellationToken cancellationToken);
    Task<ConversationPageResult> ListAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken);
    Task<MessagePageResult> MessagesAsync(Guid viewerId, Guid id, long? before, int limit, CancellationToken cancellationToken);
    Task<MessageResult> SendAsync(Guid viewerId, Guid id, string content, CancellationToken cancellationToken);
    Task MarkReadAsync(Guid viewerId, Guid id, Guid messageId, CancellationToken cancellationToken);
}
