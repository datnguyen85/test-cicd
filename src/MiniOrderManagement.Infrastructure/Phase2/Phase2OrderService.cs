using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Application;
using MiniOrderManagement.Application.Common.Events;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Orders;

namespace MiniOrderManagement.Infrastructure.Phase2;

internal sealed class Phase2OrderService(
    AppDbContext db,
    TimeProvider clock,
    IOrderCodeGenerator orderCodeGenerator,
    IDomainEventDispatcher eventDispatcher
) : IOrderService
{
    public async Task<CreateOrderResponse> CreateAsync(CreateOrderRequest r, CancellationToken ct)
    {
        var requested = r
            .Items.GroupBy(x => x.ProductId)
            .ToDictionary(x => x.Key, x => x.Sum(i => i.Quantity));
        if (requested.ContainsKey(Guid.Empty))
            throw new AppValidationException("Product id is required.");

        await using var tx = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            ct
        );
        var products = await db
            .Products.AsNoTracking()
            .Where(x => requested.Keys.Contains(x.Id))
            .ToListAsync(ct);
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
                    ct
                );
            if (changed == 0)
                throw new ConflictException($"Insufficient stock for '{product.Name}'.");
        }

        var now = clock.GetUtcNow();
        var order = new Order(
            orderCodeGenerator.Create(now),
            r.CustomerName,
            r.CustomerEmail,
            products.Select(x => (x.Id, x.Name, x.Price, requested[x.Id])),
            now
        );
        db.Add(order);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await eventDispatcher.DispatchAsync(
            new OrderCreatedDomainEvent(
                Guid.NewGuid(),
                now,
                order.Id,
                order.OrderCode,
                order.TotalAmount
            ),
            ct
        );
        return new(order.Id, order.OrderCode, order.Status, order.TotalAmount);
    }

    public async Task<OrderResponse?> GetAsync(Guid id, CancellationToken ct) =>
        await Query().Where(x => x.Id == id).Select(x => Map(x)).SingleOrDefaultAsync(ct);

    public async Task<OrderSearchResponse> SearchAsync(OrderSearchRequest r, CancellationToken ct)
    {
        var page = Math.Max(1, r.Page);
        var size = Math.Clamp(r.PageSize, 1, 100);
        var query = Query();
        if (!string.IsNullOrWhiteSpace(r.OrderCode))
            query = query.Where(x => x.OrderCode == r.OrderCode.Trim());
        if (!string.IsNullOrWhiteSpace(r.CustomerEmail))
            query = query.Where(x => x.CustomerEmail == r.CustomerEmail.Trim());
        if (r.Status is not null)
            query = query.Where(x => x.Status == r.Status);
        if (r.CreatedFrom is not null)
            query = query.Where(x => x.CreatedAt >= r.CreatedFrom);
        if (r.CreatedTo is not null)
            query = query.Where(x => x.CreatedAt <= r.CreatedTo);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => Map(x))
            .ToListAsync(ct);
        return new(items, page, size, total);
    }

    public async Task CancelAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow();
        var order = await db
            .Orders.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.OrderCode,
                x.Status,
            })
            .SingleOrDefaultAsync(ct);
        if (order is null)
            throw new NotFoundException("Order not found.");

        var changed = await db
            .Orders.Where(x => x.Id == id && x.Status == OrderStatus.PendingPayment)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.Status, OrderStatus.Cancelled)
                        .SetProperty(x => x.UpdatedAt, now),
                ct
            );
        if (changed == 0)
            throw new ConflictException("Only pending orders can be cancelled.");

        var items = await db.OrderItems.AsNoTracking().Where(x => x.OrderId == id).ToListAsync(ct);
        foreach (var item in items)
            await db
                .Products.Where(x => x.Id == item.ProductId)
                .ExecuteUpdateAsync(
                    setters =>
                        setters
                            .SetProperty(x => x.StockQuantity, x => x.StockQuantity + item.Quantity)
                            .SetProperty(x => x.UpdatedAt, now),
                    ct
                );
        await tx.CommitAsync(ct);

        await eventDispatcher.DispatchAsync(
            new OrderCancelledDomainEvent(Guid.NewGuid(), now, order.Id, order.OrderCode),
            ct
        );
    }

    private IQueryable<Order> Query() => db.Orders.AsNoTracking().Include(x => x.Items);

    private static OrderResponse Map(Order x) =>
        new(
            x.Id,
            x.OrderCode,
            x.CustomerName,
            x.CustomerEmail,
            x.Status,
            x.TotalAmount,
            x.CreatedAt,
            x.UpdatedAt,
            x.Items.Select(i => new OrderItemResponse(
                    i.ProductId,
                    i.ProductName,
                    i.UnitPrice,
                    i.Quantity,
                    i.LineTotal
                ))
                .ToList()
        );
}
