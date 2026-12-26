using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Infrastructure.Notifications;
using SocialMedia.Api.Features.Notifications;

namespace SocialMedia.Tests.Integration;

public sealed class NotificationOutageTests : ApiTest
{
    protected override void ConfigureHost(IWebHostBuilder builder) =>
        builder.UseSetting("RabbitMQ:Uri", "amqp://127.0.0.1:1");

    [Fact]
    public async Task Broker_outage_keeps_one_pending_like_and_the_inbox_readable()
    {
        var author = await Register("author");
        var reader = await Register("reader");
        var post = await Post(author.Http);
        var path = $"/posts/{post.Id}/like";
        await Expect(reader.Http, "PUT", path, 204);
        await Expect(reader.Http, "PUT", path, 204);
        await Expect(author.Http, "PUT", path, 204);

        var page = await Json<NotificationPageResponse>(author.Http, "GET", "/notifications", 200);
        Assert.Equal(1, page.UnreadCount);
        var id = Assert.Single(page.Items).Id;
        await InDb(async db =>
        {
            var outbox = new NotificationOutbox(db);
            await Assert.ThrowsAsync<IOException>(() => outbox.PublishBatchAsync(
                (_, _) => throw new IOException("Lost confirmation"), CancellationToken.None));
            Assert.Equal(id, await db.Notifications.Where(n => n.PendingDelivery).Select(n => n.Id).SingleAsync());

            var sent = new List<NotificationHint>();
            await outbox.PublishBatchAsync((hint, _) =>
            {
                sent.Add(hint);
                return Task.CompletedTask;
            }, CancellationToken.None);
            Assert.Equal(new NotificationHint(id, author.Account.Id), Assert.Single(sent));
            Assert.False(await db.Notifications.AnyAsync(n => n.PendingDelivery));
        });
    }
}

public sealed class NotificationDeliveryTests : PresenceSocketTest
{
    private sealed class RabbitFactAttribute : FactAttribute
    {
        public RabbitFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SOCIALMEDIA_TEST_RABBITMQ")))
                Skip = "Set SOCIALMEDIA_TEST_RABBITMQ to a test AMQP URI.";
        }
    }

    protected override void ConfigureHost(IWebHostBuilder builder) =>
        builder.UseSetting("RabbitMQ:Uri", Environment.GetEnvironmentVariable("SOCIALMEDIA_TEST_RABBITMQ"))
            .UseSetting("Presence:GraceSeconds", "0");

    [RabbitFact]
    public async Task Follow_refreshes_only_the_recipient_without_sending_private_data()
    {
        var recipient = await Register("recipient");
        var actor = await Register("actor");
        var other = await Register("other");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        using var inbox = await Connect(recipient.Auth.AccessToken, timeout.Token);
        using var stranger = await Connect(other.Auth.AccessToken, timeout.Token);
        await Expect(actor.Http, "PUT", $"/users/{recipient.Account.Id}/follow", 204);

        var message = await ReadType(inbox, 1, timeout.Token);
        Assert.Equal("NotificationsChanged", message.GetProperty("target").GetString());
        Assert.Empty(message.GetProperty("arguments").EnumerateArray());
        using var silence = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadType(stranger, 1, silence.Token));
        Assert.False(await InDb(db => db.Notifications.AnyAsync(n => n.PendingDelivery)));

        // Replay the same notification after a block, simulating a delayed outbox batch.
        await Expect(recipient.Http, "PUT", $"/users/{actor.Account.Id}/block", 204);
        await InDb(db => db.Notifications.ExecuteUpdateAsync(setters => setters.SetProperty(n => n.PendingDelivery, true)));
        while (await InDb(db => db.Notifications.AnyAsync(n => n.PendingDelivery)))
            await Task.Delay(100, timeout.Token);
        using var blocked = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadType(inbox, 1, blocked.Token));
    }
}
