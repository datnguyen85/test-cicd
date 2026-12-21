using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Application.Common.Events;
using MiniOrderManagement.Application.Messaging;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Orders;

namespace MiniOrderManagement.Infrastructure.Phase3;

internal sealed class Phase3OrderService(
    AppDbContext db,
    TimeProvider clock,
    IOrderCodeGenerator orderCodeGenerator,
    IDomainEventDispatcher eventDispatcher,
    IOutboxWriter outboxWriter
) : IOrderService
{
    public async Task<CreateOrderResponse> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken
    )
    {
        var requested = request
            .Items.GroupBy(x => x.ProductId)
            .ToDictionary(x => x.Key, x => x.Sum(i => i.Quantity));
        if (requested.ContainsKey(Guid.Empty))
            throw new AppValidationException("Product id is required.");

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken
        );
        var products = await db
            .Products.AsNoTracking()
            .Where(x => requested.Keys.Contains(x.Id))
            .ToListAsync(cancellationToken);
        if (products.Count != requested.Count)
            throw new NotFoundException("One or more products do not exist.");

        foreach (var product in products)
        {
            if (!product.IsActive)
                throw new ConflictException($"Product '{product.Name}' is inactive.");
            var quantity = requested[product.Id];
            var changed = await db
                .Products.Where(x =>
                    x.Id == product.Id && x.IsActive && x.StockQuantity >= quantity
                )
                .ExecuteUpdateAsync(
                    setters =>
                        setters
                            .SetProperty(x => x.StockQuantity, x => x.StockQuantity - quantity)
                            .SetProperty(x => x.UpdatedAt, clock.GetUtcNow()),
                    cancellationToken
                );
            if (changed == 0)
                throw new ConflictException($"Insufficient stock for '{product.Name}'.");
        }

        var now = clock.GetUtcNow();
        var order = new Order(
            orderCodeGenerator.Create(now),
            request.CustomerName,
            request.CustomerEmail,
            products.Select(x => (x.Id, x.Name, x.Price, requested[x.Id])),
            now
        );
        var integrationEvent = new OrderCreatedIntegrationEvent(
            Guid.NewGuid(),
            now,
            order.Id,
            order.OrderCode,
            order.CustomerEmail,
            order.TotalAmount
        );
        db.Orders.Add(order);
        outboxWriter.Add(
            integrationEvent,
            MessagingTopology.OrderExchange,
            MessagingTopology.OrderCreatedRoutingKey
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await eventDispatcher.DispatchAsync(
            new OrderCreatedDomainEvent(
                integrationEvent.EventId,
                now,
                order.Id,
                order.OrderCode,
                order.TotalAmount
            ),
            cancellationToken
        );
        return new(order.Id, order.OrderCode, order.Status, order.TotalAmount);
    }

    public async Task<OrderResponse?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await Query()
            .Where(x => x.Id == id)
            .Select(x => Map(x))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<OrderSearchResponse> SearchAsync(
        OrderSearchRequest request,
        CancellationToken cancellationToken
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var query = Query();
        if (!string.IsNullOrWhiteSpace(request.OrderCode))
            query = query.Where(x => x.OrderCode == request.OrderCode.Trim());
        if (!string.IsNullOrWhiteSpace(request.CustomerEmail))
            query = query.Where(x => x.CustomerEmail == request.CustomerEmail.Trim());
        if (request.Status is not null)
            query = query.Where(x => x.Status == request.Status);
        if (request.CreatedFrom is not null)
            query = query.Where(x => x.CreatedAt >= request.CreatedFrom);
        if (request.CreatedTo is not null)
            query = query.Where(x => x.CreatedAt <= request.CreatedTo);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => Map(x))
            .ToListAsync(cancellationToken);
        return new(items, page, pageSize, total);
    }

    public async Task CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var order = await db
            .Orders.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.OrderCode,
                x.CustomerEmail,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (order is null)
            throw new NotFoundException("Order not found.");

        var changed = await db
            .Orders.Where(x => x.Id == id && x.Status == OrderStatus.PendingPayment)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.Status, OrderStatus.Cancelled)
                        .SetProperty(x => x.UpdatedAt, now),
                cancellationToken
            );
        if (changed == 0)
            throw new ConflictException("Only pending orders can be cancelled.");

        var items = await db
            .OrderItems.AsNoTracking()
            .Where(x => x.OrderId == id)
            .ToListAsync(cancellationToken);
        foreach (var item in items)
            await db
                .Products.Where(x => x.Id == item.ProductId)
                .ExecuteUpdateAsync(
                    setters =>
                        setters
                            .SetProperty(x => x.StockQuantity, x => x.StockQuantity + item.Quantity)
                            .SetProperty(x => x.UpdatedAt, now),
                    cancellationToken
                );

        var integrationEvent = new OrderCancelledIntegrationEvent(
            Guid.NewGuid(),
            now,
            order.Id,
            order.OrderCode,
            order.CustomerEmail
        );
        outboxWriter.Add(
            integrationEvent,
            MessagingTopology.OrderExchange,
            MessagingTopology.OrderCancelledRoutingKey
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await eventDispatcher.DispatchAsync(
            new OrderCancelledDomainEvent(integrationEvent.EventId, now, order.Id, order.OrderCode),
            cancellationToken
        );
    }

    private IQueryable<Order> Query() => db.Orders.AsNoTracking().Include(x => x.Items);

    private static OrderResponse Map(Order order) =>
        new(
            order.Id,
            order.OrderCode,
            order.CustomerName,
            order.CustomerEmail,
            order.Status,
            order.TotalAmount,
            order.CreatedAt,
            order.UpdatedAt,
            order
                .Items.Select(item => new OrderItemResponse(
                    item.ProductId,
                    item.ProductName,
                    item.UnitPrice,
                    item.Quantity,
                    item.LineTotal
                ))
                .ToList()
        );
}
