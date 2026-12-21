namespace MiniOrderManagement.Application.Messaging;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
}

public sealed record OrderCreatedIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    string OrderCode,
    string CustomerEmail,
    decimal TotalAmount
) : IIntegrationEvent;

public sealed record OrderCancelledIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    string OrderCode,
    string CustomerEmail
) : IIntegrationEvent;

public sealed record PaymentCompletedIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    Guid PaymentId,
    string OrderCode,
    decimal Amount
) : IIntegrationEvent;

public static class MessagingTopology
{
    public const string OrderExchange = "order.events";
    public const string PaymentExchange = "payment.events";
    public const string DeadLetterExchange = "dead-letter.events";
    public const string OrderCreatedRoutingKey = "order.created";
    public const string OrderCancelledRoutingKey = "order.cancelled";
    public const string PaymentCompletedRoutingKey = "payment.completed";
}

public interface IOutboxWriter
{
    void Add<TEvent>(TEvent integrationEvent, string exchange, string routingKey)
        where TEvent : IIntegrationEvent;
}
