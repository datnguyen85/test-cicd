using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Domain.Messaging;
using MiniOrderManagement.Infrastructure;
using MiniOrderManagement.Worker.RabbitMq;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MiniOrderManagement.Worker;

public sealed class RabbitMqConsumerWorker(
    IServiceScopeFactory scopeFactory,
    RabbitMqConnection rabbitMq,
    TimeProvider clock,
    ILogger<RabbitMqConsumerWorker> logger
) : BackgroundService
{
    private const int MaximumRetryCount = 3;
    private IChannel? channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await rabbitMq.GetAsync(stoppingToken);
        channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await RabbitMqTopology.DeclareAsync(channel, stoppingToken);
        await channel.BasicQosAsync(0, 10, false, stoppingToken);

        foreach (var queue in RabbitMqTopology.Queues)
        {
            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += (_, args) => ConsumeAsync(queue, args, stoppingToken);
            await channel.BasicConsumeAsync(queue.Name, autoAck: false, consumer, stoppingToken);
        }

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private async Task ConsumeAsync(
        QueueDefinition queue,
        BasicDeliverEventArgs args,
        CancellationToken cancellationToken
    )
    {
        var body = args.Body.ToArray();

        try
        {
            if (!Guid.TryParse(args.BasicProperties.MessageId, out var eventId))
            {
                throw new InvalidOperationException(
                    "RabbitMQ message does not contain a valid event id."
                );
            }

            await ProcessOnceAsync(queue, eventId, body, cancellationToken);
            await channel!.BasicAckAsync(args.DeliveryTag, multiple: false, cancellationToken);
        }
        catch (Exception exception)
        {
            var retryCount = GetRetryCount(args.BasicProperties.Headers, queue.Name);
            logger.LogError(
                exception,
                "Consumer {ConsumerName} failed message {MessageId} at retry {RetryCount}",
                queue.Name,
                args.BasicProperties.MessageId,
                retryCount
            );

            if (retryCount < MaximumRetryCount)
            {
                await channel!.BasicNackAsync(
                    args.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken
                );
                return;
            }

            await PublishToDeadLetterAsync(queue, args.BasicProperties, body, cancellationToken);
            await channel!.BasicAckAsync(args.DeliveryTag, multiple: false, cancellationToken);
        }
    }

    private async Task ProcessOnceAsync(
        QueueDefinition queue,
        Guid eventId,
        byte[] body,
        CancellationToken cancellationToken
    )
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (
            await db.ProcessedMessages.AnyAsync(
                x => x.ConsumerName == queue.Name && x.EventId == eventId,
                cancellationToken
            )
        )
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        db.ProcessedMessages.Add(new ProcessedMessage(queue.Name, eventId, clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Consumer {ConsumerName} handled integration event {EventId}: {Payload}",
            queue.Name,
            eventId,
            Encoding.UTF8.GetString(body)
        );
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task PublishToDeadLetterAsync(
        QueueDefinition queue,
        IReadOnlyBasicProperties originalProperties,
        byte[] body,
        CancellationToken cancellationToken
    )
    {
        var properties = new BasicProperties
        {
            Persistent = true,
            MessageId = originalProperties.MessageId,
            Type = originalProperties.Type,
            ContentType = originalProperties.ContentType,
            Headers = originalProperties.Headers,
        };

        await channel!.BasicPublishAsync(
            MiniOrderManagement.Application.Messaging.MessagingTopology.DeadLetterExchange,
            queue.Name,
            mandatory: true,
            properties,
            body,
            cancellationToken
        );
    }

    private static long GetRetryCount(IDictionary<string, object?>? headers, string consumerQueue)
    {
        if (headers is null || !headers.TryGetValue("x-death", out var value))
        {
            return 0;
        }

        if (value is not IList<object> deaths)
        {
            return 0;
        }

        long count = 0;
        foreach (var death in deaths)
        {
            if (
                death is IDictionary<string, object?> values
                && values.TryGetValue("queue", out var rawQueue)
                && DecodeHeader(rawQueue) == consumerQueue
                && values.TryGetValue("reason", out var rawReason)
                && DecodeHeader(rawReason) == "rejected"
                && values.TryGetValue("count", out var rawCount)
            )
            {
                count += Convert.ToInt64(rawCount);
            }
        }

        return count;
    }

    private static string? DecodeHeader(object? value) =>
        value switch
        {
            byte[] bytes => Encoding.UTF8.GetString(bytes),
            string text => text,
            _ => null,
        };

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        if (channel is not null)
        {
            await channel.DisposeAsync();
        }
    }
}
