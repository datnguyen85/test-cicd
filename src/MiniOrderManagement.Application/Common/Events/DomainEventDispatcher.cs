using MediatR;
using Microsoft.Extensions.Logging;
using MiniOrderManagement.Domain.Common;

namespace MiniOrderManagement.Application.Common.Events;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken);
}

public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;

internal sealed class DomainEventDispatcher(IPublisher publisher) : IDomainEventDispatcher
{
    public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var notificationType = typeof(DomainEventNotification<>).MakeGenericType(
            domainEvent.GetType()
        );
        var notification =
            Activator.CreateInstance(notificationType, domainEvent)
            ?? throw new InvalidOperationException("Could not create domain event notification.");
        return publisher.Publish(notification, cancellationToken);
    }
}

internal sealed class DomainEventLoggingHandler<TDomainEvent>(
    ILogger<DomainEventLoggingHandler<TDomainEvent>> logger
) : INotificationHandler<DomainEventNotification<TDomainEvent>>
    where TDomainEvent : IDomainEvent
{
    public Task Handle(
        DomainEventNotification<TDomainEvent> notification,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Domain event {EventType} with id {EventId} was dispatched",
            typeof(TDomainEvent).Name,
            notification.DomainEvent.EventId
        );
        return Task.CompletedTask;
    }
}
