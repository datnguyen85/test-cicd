namespace MiniOrderManagement.Domain.Orders;

public enum OrderStatus
{
    PendingPayment,
    Paid,
    Cancelled,
}

public sealed class OrderItem
{
    private OrderItem() { }

    internal OrderItem(Guid productId, string name, decimal price, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        Id = Guid.NewGuid();
        ProductId = productId;
        ProductName = name;
        UnitPrice = price;
        Quantity = quantity;
        LineTotal = price * quantity;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = "";
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
}

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    private Order() { }

    public Order(
        string code,
        string customer,
        string email,
        IEnumerable<(Guid Id, string Name, decimal Price, int Quantity)> items,
        DateTimeOffset now
    )
    {
        if (string.IsNullOrWhiteSpace(customer) || string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Customer and email are required.");
        Id = Guid.NewGuid();
        OrderCode = code;
        CustomerName = customer.Trim();
        CustomerEmail = email.Trim();
        Status = OrderStatus.PendingPayment;
        CreatedAt = UpdatedAt = now;
        _items.AddRange(items.Select(x => new OrderItem(x.Id, x.Name, x.Price, x.Quantity)));
        if (_items.Count == 0)
            throw new ArgumentException("Items are required.");
        TotalAmount = _items.Sum(x => x.LineTotal);
    }

    public Guid Id { get; private set; }
    public string OrderCode { get; private set; } = "";
    public string CustomerName { get; private set; } = "";
    public string CustomerEmail { get; private set; } = "";
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items;
}
