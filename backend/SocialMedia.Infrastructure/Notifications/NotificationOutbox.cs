using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class NotificationDelivery(string? uri)
{
    public bool Enabled => !string.IsNullOrWhiteSpace(uri);
    public Uri Broker => new(uri!);
}

internal sealed record NotificationHint(Guid Id, Guid RecipientId);

internal sealed class NotificationOutbox(AppDbContext db)
{
    private const int BatchSize = 50;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(30);

    public async Task<bool> PublishBatchAsync(Func<NotificationHint, CancellationToken, Task> publish, CancellationToken token)
    {
        // Start before the claim and leave time to record confirms before lease expiry.
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(LeaseDuration - TimeSpan.FromSeconds(10));
        var leaseId = Guid.NewGuid();
        var hints = await ClaimAsync(leaseId, budget.Token);
        if (hints.Count == 0)
            return false;

        var confirmed = new List<Guid>(hints.Count);
        try
        {
            foreach (var hint in hints)
            {
                budget.Token.ThrowIfCancellationRequested();
                await publish(hint, budget.Token);
                confirmed.Add(hint.Id);
            }
        }
        finally
        {
            // A crash or an unavailable database leaves the lease to expire.
            if (!token.IsCancellationRequested)
                await FinishAsync(leaseId, hints, confirmed, token);
        }
        return hints.Count == BatchSize;
    }

    // Row locks last only for this statement. The lease covers broker I/O after commit.
    private Task<List<NotificationHint>> ClaimAsync(Guid leaseId, CancellationToken token) =>
        db.Database.SqlQuery<NotificationHint>($"""
            WITH candidates AS (
                SELECT "Id" FROM "Notifications"
                WHERE "PendingDelivery"
                  AND ("DeliveryLeaseUntil" IS NULL OR "DeliveryLeaseUntil" <= now())
                ORDER BY "CreatedAt", "Id"
                LIMIT {BatchSize}
                FOR UPDATE SKIP LOCKED
            ), claimed AS (
                UPDATE "Notifications" AS n
                SET "DeliveryLeaseId" = {leaseId}, "DeliveryLeaseUntil" = now() + {LeaseDuration}
                FROM candidates AS c
                WHERE n."Id" = c."Id"
                RETURNING n."Id", n."RecipientId", n."CreatedAt"
            )
            SELECT "Id", "RecipientId" FROM claimed ORDER BY "CreatedAt", "Id"
            """).ToListAsync(token);

    private Task FinishAsync(Guid leaseId, List<NotificationHint> hints, List<Guid> confirmed, CancellationToken token)
    {
        // Match the primary keys for a bounded update and the lease to reject stale confirms.
        var ids = hints.Select(h => h.Id).ToArray();
        return db.Notifications.Where(n => ids.Contains(n.Id) && n.DeliveryLeaseId == leaseId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(n => n.PendingDelivery, n => !confirmed.Contains(n.Id))
                .SetProperty(n => n.DeliveryLeaseId, (Guid?)null)
                .SetProperty(n => n.DeliveryLeaseUntil, (DateTimeOffset?)null), token);
    }
}
