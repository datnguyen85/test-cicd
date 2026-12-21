using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Products;

namespace MiniOrderManagement.Infrastructure.Migrations;

internal static class Phase1Model
{
    internal static void Build(ModelBuilder m)
    {
        m.Entity<Product>(b =>
        {
            b.ToTable("Products");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Sku).HasMaxLength(50).IsRequired();
            b.HasIndex(x => x.Sku).IsUnique();
            b.Property(x => x.Price).HasPrecision(18, 2);
        });
        m.Entity<Order>(b =>
        {
            b.ToTable("Orders");
            b.HasKey(x => x.Id);
            b.Property(x => x.OrderCode).HasMaxLength(30);
            b.HasIndex(x => x.OrderCode).IsUnique();
            b.Property(x => x.CustomerName).HasMaxLength(200);
            b.Property(x => x.CustomerEmail).HasMaxLength(320);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.TotalAmount).HasPrecision(18, 2);
            b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderId);
            b.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        m.Entity<OrderItem>(b =>
        {
            b.ToTable("OrderItems");
            b.HasKey(x => x.Id);
            b.Property(x => x.ProductName).HasMaxLength(200);
            b.Property(x => x.UnitPrice).HasPrecision(18, 2);
            b.Property(x => x.LineTotal).HasPrecision(18, 2);
            b.HasIndex(x => x.OrderId);
        });
    }
}
