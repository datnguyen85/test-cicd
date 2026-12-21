namespace MiniOrderManagement.Domain.Products;

public sealed class Product
{
    private Product() { }

    public Product(string name, string sku, decimal price, int stock, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        Update(name, sku, price, stock, true, now);
        CreatedAt = now;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Sku { get; private set; } = "";
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(
        string name,
        string sku,
        decimal price,
        int stock,
        bool active,
        DateTimeOffset now
    )
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.");
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU is required.");
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));
        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock));
        Name = name.Trim();
        Sku = sku.Trim().ToUpperInvariant();
        Price = price;
        StockQuantity = stock;
        IsActive = active;
        UpdatedAt = now;
    }
}
