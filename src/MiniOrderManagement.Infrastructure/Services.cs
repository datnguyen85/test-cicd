using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniOrderManagement.Application;
using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Products;
using Npgsql;

namespace MiniOrderManagement.Infrastructure;

internal sealed class ProductService(AppDbContext db, TimeProvider clock) : IProductService
{
    public async Task<ProductResponse> CreateAsync(CreateProductRequest r, CancellationToken ct)
    {
        var x = new Product(r.Name, r.Sku, r.Price, r.StockQuantity, clock.GetUtcNow());
        db.Add(x);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e)
            when (e.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new ConflictException("SKU already exists.");
        }
        return Map(x);
    }

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken ct) =>
        await db.Products.AsNoTracking().OrderBy(x => x.Name).Select(x => Map(x)).ToListAsync(ct);

    public async Task<ProductResponse?> GetAsync(Guid id, CancellationToken ct) =>
        await db
            .Products.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => Map(x))
            .SingleOrDefaultAsync(ct);

    public async Task<ProductResponse?> UpdateAsync(
        Guid id,
        UpdateProductRequest r,
        CancellationToken ct
    )
    {
        var x = await db.Products.FindAsync([id], ct);
        if (x is null)
            return null;
        x.Update(r.Name, r.Sku, r.Price, r.StockQuantity, r.IsActive, clock.GetUtcNow());
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e)
            when (e.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new ConflictException("SKU already exists.");
        }
        return Map(x);
    }

    private static ProductResponse Map(Product x) =>
        new(x.Id, x.Name, x.Sku, x.Price, x.StockQuantity, x.IsActive, x.CreatedAt, x.UpdatedAt);
}

internal sealed class OrderService(AppDbContext db, TimeProvider clock) : IOrderService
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
        foreach (var p in products)
        {
            if (!p.IsActive)
                throw new ConflictException($"Product '{p.Name}' is inactive.");
            var q = requested[p.Id];
            var changed = await db
                .Products.Where(x => x.Id == p.Id && x.IsActive && x.StockQuantity >= q)
                .ExecuteUpdateAsync(
                    s =>
                        s.SetProperty(x => x.StockQuantity, x => x.StockQuantity - q)
                            .SetProperty(x => x.UpdatedAt, clock.GetUtcNow()),
                    ct
                );
            if (changed == 0)
                throw new ConflictException($"Insufficient stock for '{p.Name}'.");
        }
        var now = clock.GetUtcNow();
        var order = new Order(
            $"ORD-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..30],
            r.CustomerName,
            r.CustomerEmail,
            products.Select(x => (x.Id, x.Name, x.Price, requested[x.Id])),
            now
        );
        db.Add(order);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(order.Id, order.OrderCode, order.Status, order.TotalAmount);
    }

    public async Task<OrderResponse?> GetAsync(Guid id, CancellationToken ct) =>
        await Query().Where(x => x.Id == id).Select(x => Map(x)).SingleOrDefaultAsync(ct);

    public async Task<OrderSearchResponse> SearchAsync(OrderSearchRequest r, CancellationToken ct)
    {
        var page = Math.Max(1, r.Page);
        var size = Math.Clamp(r.PageSize, 1, 100);
        var q = Query();
        if (!string.IsNullOrWhiteSpace(r.OrderCode))
            q = q.Where(x => x.OrderCode == r.OrderCode.Trim());
        if (!string.IsNullOrWhiteSpace(r.CustomerEmail))
            q = q.Where(x => x.CustomerEmail == r.CustomerEmail.Trim());
        if (r.Status is not null)
            q = q.Where(x => x.Status == r.Status);
        if (r.CreatedFrom is not null)
            q = q.Where(x => x.CreatedAt >= r.CreatedFrom);
        if (r.CreatedTo is not null)
            q = q.Where(x => x.CreatedAt <= r.CreatedTo);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt)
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
        var changed = await db
            .Orders.Where(x => x.Id == id && x.Status == OrderStatus.PendingPayment)
            .ExecuteUpdateAsync(
                s =>
                    s.SetProperty(x => x.Status, OrderStatus.Cancelled)
                        .SetProperty(x => x.UpdatedAt, now),
                ct
            );
        if (changed == 0)
        {
            var exists = await db.Orders.AnyAsync(x => x.Id == id, ct);
            if (!exists)
                throw new NotFoundException("Order not found.");
            throw new ConflictException("Only pending orders can be cancelled.");
        }
        var items = await db.OrderItems.AsNoTracking().Where(x => x.OrderId == id).ToListAsync(ct);
        foreach (var i in items)
            await db
                .Products.Where(x => x.Id == i.ProductId)
                .ExecuteUpdateAsync(
                    s =>
                        s.SetProperty(x => x.StockQuantity, x => x.StockQuantity + i.Quantity)
                            .SetProperty(x => x.UpdatedAt, now),
                    ct
                );
        await tx.CommitAsync(ct);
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

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config
    )
    {
        services.AddDbContext<AppDbContext>(o =>
            o.UseNpgsql(
                config.GetConnectionString("Database")
                    ?? throw new InvalidOperationException("Database connection string missing.")
            )
        );
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderService, OrderService>();
        return services;
    }
}
