using MiniOrderManagement.Application.Messaging;
using RabbitMQ.Client;

namespace MiniOrderManagement.Worker.RabbitMq;

public static class RabbitMqTopology
{
    public const string RetryExchange = "retry.events";
    public static readonly QueueDefinition[] Queues =
    [
        new(
            "notification.order-created",
            MessagingTopology.OrderExchange,
            MessagingTopology.OrderCreatedRoutingKey
        ),
        new(
            "notification.order-cancelled",
            MessagingTopology.OrderExchange,
            MessagingTopology.OrderCancelledRoutingKey
        ),
        new(
            "order.payment-completed",
            MessagingTopology.PaymentExchange,
            MessagingTopology.PaymentCompletedRoutingKey
        ),
    ];

    public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken)
    {
        foreach (
            var exchange in new[]
            {
                MessagingTopology.OrderExchange,
                MessagingTopology.PaymentExchange,
                MessagingTopology.DeadLetterExchange,
                RetryExchange,
            }
        )
            await channel.ExchangeDeclareAsync(
                exchange,
                ExchangeType.Direct,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken
            );

        foreach (var queue in Queues)
        {
            var retryQueue = $"{queue.Name}.retry";
            var deadQueue = $"{queue.Name}.dead";
            await channel.QueueDeclareAsync(
                queue.Name,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = RetryExchange,
                    ["x-dead-letter-routing-key"] = retryQueue,
                },
                cancellationToken: cancellationToken
            );
            await channel.QueueBindAsync(
                queue.Name,
                queue.Exchange,
                queue.RoutingKey,
                cancellationToken: cancellationToken
            );
            await channel.QueueDeclareAsync(
                retryQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-message-ttl"] = 5000,
                    ["x-dead-letter-exchange"] = queue.Exchange,
                    ["x-dead-letter-routing-key"] = queue.RoutingKey,
                },
                cancellationToken: cancellationToken
            );
            await channel.QueueBindAsync(
                retryQueue,
                RetryExchange,
                retryQueue,
                cancellationToken: cancellationToken
            );
            await channel.QueueDeclareAsync(
                deadQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken
            );
            await channel.QueueBindAsync(
                deadQueue,
                MessagingTopology.DeadLetterExchange,
                queue.Name,
                cancellationToken: cancellationToken
            );
        }
    }
}

public sealed record QueueDefinition(string Name, string Exchange, string RoutingKey);
