using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Messages;
using SocialMedia.Application.Users;
using SocialMedia.Domain.Messages;
using SocialMedia.Domain.SocialGraph;

namespace SocialMedia.Infrastructure.Messages;

internal sealed class EfConversationStore(AppDbContext db, Visibility visibility, SocialPairLock pairLock, TimeProvider time) : IConversationStore
{
    public async Task<(ConversationResult Conversation, bool Created)> OpenAsync(Guid viewerId, Guid otherId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfConversationStore.OpenAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await pairLock.AcquireAsync(viewerId, otherId, cancellationToken);
        await visibility.EnsureUserAsync(viewerId, otherId, cancellationToken);
        var (first, second) = SocialPair.Order(viewerId, otherId);
        var existing = await db.Conversations.AsNoTracking().Where(conversation => conversation.FirstUserId == first && conversation.SecondUserId == second)
            .Select(conversation => (Guid?)conversation.Id).SingleOrDefaultAsync(cancellationToken);
        var id = existing ?? Guid.NewGuid();
        if (existing is null)
        {
            var now = time.GetUtcNow();
            db.Conversations.Add(new Conversation { Id = id, FirstUserId = first, SecondUserId = second, CreatedAt = now, LastActivityAt = now });
            db.ConversationReadStates.AddRange(new ConversationReadState { ConversationId = id, UserId = first },
                new ConversationReadState { ConversationId = id, UserId = second });
            await db.SaveChangesAsync(cancellationToken);
        }
        var result = await Project(Visible(viewerId).Where(conversation => conversation.Id == id), viewerId).SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (result, existing is null);
    }

    public async Task<ConversationPageResult> ListAsync(Guid viewerId, string? cursor, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfConversationStore.ListAsync");
        var conversations = Visible(viewerId);
        if (TimelineCursor.Decode(cursor) is { } point)
            conversations = conversations.Where(conversation => EF.Functions.LessThan(ValueTuple.Create(conversation.LastActivityAt, conversation.Id), ValueTuple.Create(point.CreatedAt, point.Id)));
        var items = await Project(conversations.OrderByDescending(conversation => conversation.LastActivityAt).ThenByDescending(conversation => conversation.Id), viewerId)
            .Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = items.Count > limit;
        if (hasMore)
            items.RemoveAt(limit);
        return new ConversationPageResult(items, hasMore ? TimelineCursor.Encode(new TimelinePosition(items[^1].LastActivityAt, items[^1].Id)) : null);
    }

    public async Task<MessagePageResult> MessagesAsync(Guid viewerId, Guid id, long? before, int limit, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfConversationStore.MessagesAsync");
        await EnsureVisibleAsync(viewerId, id, cancellationToken);
        var query = db.Messages.AsNoTracking().Where(message => message.ConversationId == id);
        if (before is { } sequence)
            query = query.Where(message => message.Sequence < sequence);
        var rows = await query.OrderByDescending(message => message.Sequence).Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = rows.Count > limit;
        if (hasMore)
            rows.RemoveAt(limit);
        return new MessagePageResult(rows.Select(MapMessage).ToArray(), hasMore ? rows[^1].Sequence : null);
    }

    public async Task<MessageResult> SendAsync(Guid viewerId, Guid id, string content, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfConversationStore.SendAsync");
        var otherId = await FindOtherAsync(viewerId, id, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await pairLock.AcquireAsync(viewerId, otherId, cancellationToken);
        await EnsureVisibleAsync(viewerId, id, cancellationToken);
        var conversation = await db.Conversations.SingleAsync(item => item.Id == id, cancellationToken);
        var now = time.GetUtcNow();
        var message = new Message { Id = Guid.NewGuid(), ConversationId = id, SenderId = viewerId, Content = content, CreatedAt = now };
        db.Messages.Add(message);
        conversation.LastActivityAt = ConversationActivity.Advance(conversation.LastActivityAt, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return MapMessage(message);
    }

    public async Task MarkReadAsync(Guid viewerId, Guid id, Guid messageId, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfConversationStore.MarkReadAsync");
        await EnsureVisibleAsync(viewerId, id, cancellationToken);
        var sequence = await db.Messages.Where(message => message.ConversationId == id && message.Id == messageId)
            .Select(message => (long?)message.Sequence).SingleOrDefaultAsync(cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "Message not found in this conversation.");
        await db.ConversationReadStates.Where(state => state.ConversationId == id && state.UserId == viewerId && state.LastReadSequence < sequence)
            .ExecuteUpdateAsync(update => update.SetProperty(state => state.LastReadSequence, sequence), cancellationToken);
    }

    private IQueryable<Conversation> Visible(Guid viewerId)
    {
        var users = visibility.Users(viewerId).Select(user => user.Id);
        return db.Conversations.AsNoTracking().Where(conversation =>
            (conversation.FirstUserId == viewerId && users.Contains(conversation.SecondUserId)) ||
            (conversation.SecondUserId == viewerId && users.Contains(conversation.FirstUserId)));
    }

    private static IQueryable<ConversationResult> Project(IQueryable<Conversation> conversations, Guid viewerId) => conversations.Select(conversation => new ConversationResult(
        conversation.Id,
        new UserSummary(conversation.FirstUserId == viewerId ? conversation.SecondUserId : conversation.FirstUserId,
            conversation.FirstUserId == viewerId ? conversation.SecondUser.UserName! : conversation.FirstUser.UserName!,
            conversation.FirstUserId == viewerId ? conversation.SecondUser.DisplayName : conversation.FirstUser.DisplayName,
            conversation.FirstUserId == viewerId ? conversation.SecondUser.AvatarUrl : conversation.FirstUser.AvatarUrl),
        conversation.CreatedAt, conversation.LastActivityAt,
        conversation.Messages.OrderByDescending(message => message.Sequence)
            .Select(message => new MessageResult(message.Id, message.Sequence, message.ConversationId, message.SenderId, message.Content, message.CreatedAt)).FirstOrDefault(),
        conversation.Messages.Count(message => message.SenderId != viewerId && message.Sequence > conversation.ReadStates
            .Where(state => state.UserId == viewerId).Select(state => state.LastReadSequence).FirstOrDefault())));

    private async Task EnsureVisibleAsync(Guid viewerId, Guid id, CancellationToken cancellationToken)
    {
        if (!await Visible(viewerId).AnyAsync(conversation => conversation.Id == id, cancellationToken))
            throw new UseCaseException(ErrorKind.NotFound, "Conversation not found.");
    }

    private async Task<Guid> FindOtherAsync(Guid viewerId, Guid id, CancellationToken cancellationToken) =>
        await db.Conversations.AsNoTracking().Where(conversation => conversation.Id == id &&
                (conversation.FirstUserId == viewerId || conversation.SecondUserId == viewerId))
            .Select(conversation => (Guid?)(conversation.FirstUserId == viewerId ? conversation.SecondUserId : conversation.FirstUserId))
            .SingleOrDefaultAsync(cancellationToken) ?? throw new UseCaseException(ErrorKind.NotFound, "Conversation not found.");

    private static MessageResult MapMessage(Message message) => new(message.Id, message.Sequence, message.ConversationId, message.SenderId, message.Content, message.CreatedAt);
}
