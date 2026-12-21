using MediatR;
using Microsoft.Extensions.Logging;
using MiniOrderManagement.Domain.Orders;

namespace MiniOrderManagement.Application.Common.Events;

internal sealed class OrderCreatedEventHandler(ILogger<OrderCreatedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<OrderCreatedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<OrderCreatedDomainEvent> notification,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Observed order creation for {OrderId} ({OrderCode})",
            notification.DomainEvent.OrderId,
            notification.DomainEvent.OrderCode
        );
        return Task.CompletedTask;
    }
}

internal sealed class OrderCancelledEventHandler(ILogger<OrderCancelledEventHandler> logger)
    : INotificationHandler<DomainEventNotification<OrderCancelledDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<OrderCancelledDomainEvent> notification,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Observed order cancellation for {OrderId} ({OrderCode})",
            notification.DomainEvent.OrderId,
            notification.DomainEvent.OrderCode
        );
        return Task.CompletedTask;
    }
}

internal sealed class PaymentCompletedEventHandler(ILogger<PaymentCompletedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<PaymentCompletedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<PaymentCompletedDomainEvent> notification,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Observed payment completion {PaymentId} for order {OrderId}",
            notification.DomainEvent.PaymentId,
            notification.DomainEvent.OrderId
        );
        return Task.CompletedTask;
    }
}
