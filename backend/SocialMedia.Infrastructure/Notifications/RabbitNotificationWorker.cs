using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SocialMedia.Application.Notifications;

namespace SocialMedia.Infrastructure.Notifications;

internal sealed class RabbitNotificationWorker(
    NotificationDelivery delivery,
    IServiceScopeFactory scopes,
    INotificationSignal signal,
    ILogger<RabbitNotificationWorker> logger) : BackgroundService
{
    private const string Exchange = "notifications.changed.v1";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunConnectedAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                // Connection exceptions may include credentials.
                logger.LogWarning("Notification relay interrupted ({Reason}). Retrying in 5 seconds.", error.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task RunConnectedAsync(CancellationToken token)
    {
        var factory = new ConnectionFactory { Uri = delivery.Broker, AutomaticRecoveryEnabled = false };
        await using var connection = await factory.CreateConnectionAsync(token);
        using var subscription = CancellationTokenSource.CreateLinkedTokenSource(token);
        await using var subscriber = await connection.CreateChannelAsync(cancellationToken: token);
        await SubscribeAsync(subscriber, subscription);

        var confirms = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var publisher = await connection.CreateChannelAsync(confirms, token);

        async Task Publish(NotificationHint hint, CancellationToken ct)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            await publisher.BasicPublishAsync(Exchange, "", mandatory: true,
                basicProperties: new BasicProperties(), body: JsonSerializer.SerializeToUtf8Bytes(hint),
                cancellationToken: timeout.Token);
        }

        while (subscriber.IsOpen && publisher.IsOpen && !subscription.IsCancellationRequested)
        {
            bool fullBatch;
            await using (var scope = scopes.CreateAsyncScope())
            {
                var outbox = scope.ServiceProvider.GetRequiredService<NotificationOutbox>();
                fullBatch = await outbox.PublishBatchAsync(Publish, token);
            }
            if (!fullBatch)
                await Task.Delay(TimeSpan.FromSeconds(1), token);
        }
    }

    private async Task SubscribeAsync(IChannel channel, CancellationTokenSource subscription)
    {
        var token = subscription.Token;
        // Each API instance owns different sockets. Stale hints expire because the
        // inbox and its periodic refresh remain authoritative.
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Fanout, durable: true, cancellationToken: token);
        var queue = await channel.QueueDeclareAsync("", durable: false, exclusive: true, autoDelete: true,
            arguments: new Dictionary<string, object?> { ["x-message-ttl"] = 30_000, ["x-max-length"] = 1000 },
            cancellationToken: token);
        await channel.QueueBindAsync(queue.QueueName, Exchange, "", cancellationToken: token);
        await channel.BasicQosAsync(0, 16, false, token);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.UnregisteredAsync += (_, _) =>
        {
            subscription.Cancel();
            return Task.CompletedTask;
        };
        consumer.ReceivedAsync += async (_, message) =>
        {
            try
            {
                var hint = JsonSerializer.Deserialize<NotificationHint>(message.Body.Span)
                    ?? throw new JsonException("Missing notification hint.");
                await DeliverAsync(hint, token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("Discarding notification hint ({Reason}). Inbox polling will refresh.", error.GetType().Name);
            }
            await channel.BasicAckAsync(message.DeliveryTag, false, token);
        };
        await channel.BasicConsumeAsync(queue.QueueName, autoAck: false, consumer: consumer, cancellationToken: token);
    }

    private async Task DeliverAsync(NotificationHint hint, CancellationToken token)
    {
        if (!signal.IsConnected(hint.RecipientId))
            return;

        // The actor may have been blocked or the content removed since publication.
        await using var scope = scopes.CreateAsyncScope();
        var visibility = scope.ServiceProvider.GetRequiredService<NotificationVisibility>();
        if (await visibility.Visible(hint.RecipientId).AnyAsync(n => n.Id == hint.Id, token))
            await signal.RefreshAsync(hint.RecipientId, token);
    }
}
