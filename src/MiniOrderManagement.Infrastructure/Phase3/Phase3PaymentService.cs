using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Application.Common.Events;
using MiniOrderManagement.Application.Messaging;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Payments;

namespace MiniOrderManagement.Infrastructure.Phase3;

internal sealed class Phase3PaymentService(
    AppDbContext db,
    IPaymentStrategyFactory strategyFactory,
    IDomainEventDispatcher eventDispatcher,
    IOutboxWriter outboxWriter,
    TimeProvider clock
) : IPaymentService
{
    public async Task<PaymentResponse> PayAsync(
        Guid orderId,
        PayOrderRequest request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken
        );
        var order = await db
            .Orders.AsNoTracking()
            .Where(x => x.Id == orderId)
            .Select(x => new
            {
                x.Id,
                x.OrderCode,
                x.CustomerEmail,
                x.Status,
                x.TotalAmount,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (order is null)
            throw new NotFoundException("Order not found.");
        if (order.Status != OrderStatus.PendingPayment)
            throw new ConflictException("Only a pending order can be paid.");
        if (
            await db.Payments.AnyAsync(
                x => x.OrderId == orderId && x.Status == PaymentStatus.Completed,
                cancellationToken
            )
        )
            throw new ConflictException("Order has already been paid.");

        var result = await strategyFactory
            .Get(request.Method)
            .PayAsync(
                new PaymentRequest(
                    order.Id,
                    order.OrderCode,
                    order.TotalAmount,
                    order.CustomerEmail
                ),
                cancellationToken
            );
        var now = clock.GetUtcNow();
        var payment = new Payment(
            order.Id,
            request.Method,
            order.TotalAmount,
            result.Succeeded,
            result.TransactionReference,
            now
        );
        db.Payments.Add(payment);
        if (!result.Succeeded)
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            throw new ConflictException(result.Error ?? "Payment failed.");
        }

        var changed = await db
            .Orders.Where(x => x.Id == orderId && x.Status == OrderStatus.PendingPayment)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.Status, OrderStatus.Paid)
                        .SetProperty(x => x.UpdatedAt, now),
                cancellationToken
            );
        if (changed == 0)
            throw new ConflictException("Order state changed while payment was being processed.");

        var integrationEvent = new PaymentCompletedIntegrationEvent(
            Guid.NewGuid(),
            now,
            order.Id,
            payment.Id,
            order.OrderCode,
            order.TotalAmount
        );
        outboxWriter.Add(
            integrationEvent,
            MessagingTopology.PaymentExchange,
            MessagingTopology.PaymentCompletedRoutingKey
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await eventDispatcher.DispatchAsync(
            new PaymentCompletedDomainEvent(
                integrationEvent.EventId,
                now,
                order.Id,
                payment.Id,
                order.OrderCode,
                order.TotalAmount
            ),
            cancellationToken
        );
        return new(
            payment.Id,
            payment.OrderId,
            payment.Method,
            payment.Status,
            payment.Amount,
            payment.TransactionReference,
            payment.CreatedAt
        );
    }
}
