using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class NotificationDelivery(string? uri)
{
    public bool Enabled => !string.IsNullOrWhiteSpace(uri);
    public Uri Broker => new(uri!);
}

internal readonly record struct NotificationHint(Guid Id, Guid RecipientId);

internal sealed class NotificationOutbox(AppDbContext db)
{
    private const int BatchSize = 50;

    public async Task<bool> PublishBatchAsync(Func<NotificationHint, CancellationToken, Task> publish, CancellationToken token)
    {
        var hints = await db.Notifications.Where(n => n.PendingDelivery)
            .OrderBy(n => n.CreatedAt).ThenBy(n => n.Id)
            .Select(n => new NotificationHint(n.Id, n.RecipientId))
            .Take(BatchSize).ToListAsync(token);
        if (hints.Count == 0)
            return false;

        // No transaction spans broker I/O. A crash or a concurrent relay may replay
        // a batch, which is safe because the signal only invalidates cached data.
        foreach (var hint in hints)
            await publish(hint, token);

        var ids = hints.Select(h => h.Id).ToArray();
        await db.Notifications.Where(n => n.PendingDelivery && ids.Contains(n.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.PendingDelivery, false), token);
        return hints.Count == BatchSize;
    }
}
