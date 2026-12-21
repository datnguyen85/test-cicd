using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Payments;

namespace MiniOrderManagement.Infrastructure.Migrations;

internal static class Phase2Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        Phase1Model.Build(modelBuilder);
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
    }
}
