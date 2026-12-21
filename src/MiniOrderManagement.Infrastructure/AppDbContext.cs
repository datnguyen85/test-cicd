using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MiniOrderManagement.Domain.Messaging;
using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Payments;
using MiniOrderManagement.Domain.Products;

namespace MiniOrderManagement.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.ConfigureWarnings(warnings =>
            warnings.Ignore(RelationalEventId.PendingModelChangesWarning)
        );

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(builder =>
        {
            builder.ToTable("Products");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Sku).HasMaxLength(50).IsRequired();
            builder.HasIndex(x => x.Sku).IsUnique();
            builder.Property(x => x.Price).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Order>(builder =>
        {
            builder.ToTable("Orders");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrderCode).HasMaxLength(30);
            builder.HasIndex(x => x.OrderCode).IsUnique();
            builder.Property(x => x.CustomerName).HasMaxLength(200);
            builder.Property(x => x.CustomerEmail).HasMaxLength(320);
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
            builder
                .HasMany(x => x.Items)
                .WithOne()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<OrderItem>(builder =>
        {
            builder.ToTable("OrderItems");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ProductName).HasMaxLength(200);
            builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
            builder.Property(x => x.LineTotal).HasPrecision(18, 2);
            builder.HasIndex(x => x.OrderId);
        });
        modelBuilder.Entity<Payment>(builder =>
        {
            builder.ToTable("Payments");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(30);
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(x => x.Amount).HasPrecision(18, 2);
            builder.Property(x => x.TransactionReference).HasMaxLength(100);
            builder.HasIndex(x => x.OrderId).HasFilter("\"Status\" = 'Completed'").IsUnique();
            builder
                .HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("OutboxMessages");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => x.EventId).IsUnique();
            builder.HasIndex(x => new { x.ProcessedAt, x.NextRetryAt });
            builder.Property(x => x.Type).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Exchange).HasMaxLength(200).IsRequired();
            builder.Property(x => x.RoutingKey).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Payload).HasColumnType("jsonb").IsRequired();
            builder.Property(x => x.Error).HasMaxLength(2000);
        });
        modelBuilder.Entity<ProcessedMessage>(builder =>
        {
            builder.ToTable("ProcessedMessages");
            builder.HasKey(x => new { x.ConsumerName, x.EventId });
            builder.Property(x => x.ConsumerName).HasMaxLength(200);
        });
    }
}
