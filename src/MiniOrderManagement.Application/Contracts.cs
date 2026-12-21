using System.ComponentModel.DataAnnotations;
using MiniOrderManagement.Domain.Orders;

namespace MiniOrderManagement.Application;

public sealed record CreateProductRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(50)] string Sku,
    [Range(typeof(decimal), "0", "9999999999999999.99")] decimal Price,
    [Range(0, int.MaxValue)] int StockQuantity
);

public sealed record UpdateProductRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(50)] string Sku,
    [Range(typeof(decimal), "0", "9999999999999999.99")] decimal Price,
    [Range(0, int.MaxValue)] int StockQuantity,
    bool IsActive
);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public sealed record CreateOrderItemRequest(Guid ProductId, [Range(1, int.MaxValue)] int Quantity);

public sealed record CreateOrderRequest(
    [Required, MaxLength(200)] string CustomerName,
    [Required, EmailAddress, MaxLength(320)] string CustomerEmail,
    [Required, MinLength(1)] IReadOnlyList<CreateOrderItemRequest> Items
);

public sealed record CreateOrderResponse(
    Guid Id,
    string OrderCode,
    OrderStatus Status,
    decimal TotalAmount
);

public sealed record OrderItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal
);

public sealed record OrderResponse(
    Guid Id,
    string OrderCode,
    string CustomerName,
    string CustomerEmail,
    OrderStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items
);

public sealed record OrderSearchRequest(
    string? OrderCode,
    string? CustomerEmail,
    OrderStatus? Status,
    DateTimeOffset? CreatedFrom,
    DateTimeOffset? CreatedTo,
    int Page = 1,
    int PageSize = 20
);

public sealed record OrderSearchResponse(
    IReadOnlyList<OrderResponse> Items,
    int Page,
    int PageSize,
    int TotalCount
);

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest r, CancellationToken ct);
    Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken ct);
    Task<ProductResponse?> GetAsync(Guid id, CancellationToken ct);
    Task<ProductResponse?> UpdateAsync(Guid id, UpdateProductRequest r, CancellationToken ct);
}

public interface IOrderService
{
    Task<CreateOrderResponse> CreateAsync(CreateOrderRequest r, CancellationToken ct);
    Task<OrderResponse?> GetAsync(Guid id, CancellationToken ct);
    Task<OrderSearchResponse> SearchAsync(OrderSearchRequest r, CancellationToken ct);
    Task CancelAsync(Guid id, CancellationToken ct);
}

public sealed class NotFoundException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

public sealed class AppValidationException(string message) : Exception(message);
