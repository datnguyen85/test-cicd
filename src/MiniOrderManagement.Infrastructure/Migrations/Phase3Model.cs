using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Domain.Messaging;

namespace MiniOrderManagement.Infrastructure.Migrations;

internal static class Phase3Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        Phase2Model.Build(modelBuilder);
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
