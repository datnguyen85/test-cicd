using MiniOrderManagement.Domain.Common;

namespace MiniOrderManagement.Domain.Orders;

public sealed record OrderCreatedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    string OrderCode,
    decimal TotalAmount
) : IDomainEvent;

public sealed record OrderCancelledDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    string OrderCode
) : IDomainEvent;

public sealed record PaymentCompletedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    Guid PaymentId,
    string OrderCode,
    decimal Amount
) : IDomainEvent;
