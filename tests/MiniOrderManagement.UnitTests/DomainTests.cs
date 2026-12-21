using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Products;

namespace MiniOrderManagement.UnitTests;

public sealed class DomainTests
{
    [Fact]
    public void OrderCalculatesServerTotal()
    {
        var x = new Order(
            "O1",
            "Ada",
            "a@b.com",
            [(Guid.NewGuid(), "A", 12.5m, 2)],
            DateTimeOffset.UtcNow
        );
        Assert.Equal(25m, x.TotalAmount);
        Assert.Equal(OrderStatus.PendingPayment, x.Status);
    }

    [Fact]
    public void OrderRejectsZeroQuantity() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Order("O1", "Ada", "a@b.com", [(Guid.NewGuid(), "A", 1m, 0)], DateTimeOffset.UtcNow)
        );

    [Fact]
    public void ProductRejectsNegativeStock() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Product("A", "a", 1m, -1, DateTimeOffset.UtcNow)
        );
}
