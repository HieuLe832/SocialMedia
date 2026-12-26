using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Domain;
using SocialMedia.Domain.Notifications;
using SocialMedia.Infrastructure.Notifications;

namespace SocialMedia.Tests.Integration;

public sealed class NotificationOutboxTests : ApiTest
{
    [Fact]
    public async Task Another_worker_can_publish_the_next_batch_while_the_first_waits_for_confirmation()
    {
        var ids = await SeedPendingAsync(51);
        var first = new List<Guid>();
        Guid[] second = [];

        var full = await PublishAsync(async (hint, _) =>
        {
            first.Add(hint.Id);
            if (first.Count == 1)
                second = await CollectBatchAsync();
        });

        Assert.True(full);
        Assert.Equal(ids[..50], first);
        Assert.Equal(ids[50], Assert.Single(second));
        Assert.False(await InDb(db => db.Notifications.AnyAsync(n => n.PendingDelivery)));
    }

    [Fact]
    public async Task A_locked_row_does_not_block_the_rest_of_the_queue()
    {
        var ids = await SeedPendingAsync(2);
        await InDb(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlAsync(
                $"""SELECT "Id" FROM "Notifications" WHERE "Id" = {ids[0]} FOR UPDATE""");
            Assert.Equal(ids[1], Assert.Single(await CollectBatchAsync()));
            await transaction.RollbackAsync();
        });
        Assert.Equal(ids[0], Assert.Single(await CollectBatchAsync()));
    }

    [Fact]
    public async Task A_partial_failure_retries_only_unconfirmed_hints()
    {
        var ids = await SeedPendingAsync(3);
        await Assert.ThrowsAsync<IOException>(() => PublishAsync((hint, _) =>
            hint.Id == ids[1] ? throw new IOException("Lost confirmation") : Task.CompletedTask));

        Assert.Equal(ids[1..], await CollectBatchAsync());
    }

    [Fact]
    public async Task A_late_confirmation_cannot_clear_a_reclaimed_lease()
    {
        var id = Assert.Single(await SeedPendingAsync(1));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirm = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = PublishAsync(async (_, _) =>
        {
            waiting.SetResult();
            await confirm.Task.WaitAsync(timeout.Token);
        });
        await waiting.Task.WaitAsync(timeout.Token);

        // Simulate the original worker stalling past its deadline without sleeping.
        await InDb(db => db.Notifications.ExecuteUpdateAsync(setters =>
            setters.SetProperty(n => n.DeliveryLeaseUntil, DateTimeOffset.UnixEpoch)));
        await PublishAsync(async (hint, _) =>
        {
            Assert.Equal(id, hint.Id);
            confirm.SetResult();
            await original;
            Assert.True(await InDb(db => db.Notifications.AnyAsync(n => n.PendingDelivery)));
        });
        Assert.True(confirm.Task.IsCompleted);
        Assert.False(await InDb(db => db.Notifications.AnyAsync(n => n.PendingDelivery)));
    }

    [Fact]
    public async Task Upgrading_the_outbox_preserves_and_delivers_the_backlog()
    {
        var id = Assert.Single(await SeedPendingAsync(1));
        await InDb(async db =>
        {
            await db.Database.MigrateAsync("20261226143212_AddNotificationOutbox");
            await db.Database.MigrateAsync();
        });
        Assert.Equal(id, Assert.Single(await CollectBatchAsync()));
    }

    private async Task<Guid[]> CollectBatchAsync()
    {
        var sent = new List<Guid>();
        await PublishAsync((hint, _) =>
        {
            sent.Add(hint.Id);
            return Task.CompletedTask;
        });
        return sent.ToArray();
    }

    private Task<bool> PublishAsync(Func<NotificationHint, CancellationToken, Task> publish) =>
        InDb(db => new NotificationOutbox(db).PublishBatchAsync(publish, CancellationToken.None));

    private async Task<Guid[]> SeedPendingAsync(int count)
    {
        var recipient = await Register("recipient");
        var actor = await Register("actor");
        var start = DateTimeOffset.UtcNow;
        var rows = Enumerable.Range(0, count).Select(i => new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = recipient.Account.Id,
            ActorId = actor.Account.Id,
            Type = NotificationType.Follow,
            CreatedAt = start.AddSeconds(i),
            PendingDelivery = true
        }).ToArray();
        await InDb(async db =>
        {
            db.Notifications.AddRange(rows);
            await db.SaveChangesAsync();
        });
        return rows.Select(n => n.Id).ToArray();
    }
}
