using SocialMedia.Domain.Content;

namespace SocialMedia.Application.Messages;

public sealed class ConversationCommands(IConversationStore conversations)
{
    public const int MaxContentLength = ContentRules.MessageLimit;

    public Task<(ConversationResult Conversation, bool Created)> OpenAsync(Guid viewerId, Guid otherId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("ConversationCommands.OpenAsync");
        if (viewerId == otherId || otherId == Guid.Empty)
            throw new UseCaseException(ErrorKind.Validation, "Select another user.");
        return conversations.OpenAsync(viewerId, otherId, cancellationToken);
    }

    public Task<MessageResult> SendAsync(Guid viewerId, Guid id, string content, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("ConversationCommands.SendAsync");
        if (!ContentRules.TryNormalize(content, MaxContentLength, out var normalized))
            throw new UseCaseException(ErrorKind.Validation, $"Messages must contain 1–{MaxContentLength} characters without null characters.");
        return conversations.SendAsync(viewerId, id, normalized, cancellationToken);
    }

    public Task MarkReadAsync(Guid viewerId, Guid id, Guid messageId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("ConversationCommands.MarkReadAsync");
        if (messageId == Guid.Empty)
            throw new UseCaseException(ErrorKind.Validation, "Specify the last-read message.");
        return conversations.MarkReadAsync(viewerId, id, messageId, cancellationToken);
    }
}
