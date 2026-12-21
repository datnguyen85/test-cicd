using Microsoft.EntityFrameworkCore.Migrations;

namespace MiniOrderManagement.Infrastructure.Migrations;

public partial class AddOutboxMessaging : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OutboxMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(),
                EventId = table.Column<Guid>(),
                Type = table.Column<string>(maxLength: 200),
                Exchange = table.Column<string>(maxLength: 200),
                RoutingKey = table.Column<string>(maxLength: 200),
                Payload = table.Column<string>(type: "jsonb"),
                OccurredAt = table.Column<DateTimeOffset>(),
                ProcessedAt = table.Column<DateTimeOffset>(nullable: true),
                Error = table.Column<string>(maxLength: 2000, nullable: true),
                RetryCount = table.Column<int>(),
                NextRetryAt = table.Column<DateTimeOffset>(),
                LockId = table.Column<Guid>(nullable: true),
                LockedUntil = table.Column<DateTimeOffset>(nullable: true),
            },
            constraints: table => table.PrimaryKey("PK_OutboxMessages", x => x.Id)
        );
        migrationBuilder.CreateTable(
            name: "ProcessedMessages",
            columns: table => new
            {
                ConsumerName = table.Column<string>(maxLength: 200),
                EventId = table.Column<Guid>(),
                ProcessedAt = table.Column<DateTimeOffset>(),
            },
            constraints: table =>
                table.PrimaryKey("PK_ProcessedMessages", x => new { x.ConsumerName, x.EventId })
        );
        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_EventId",
            table: "OutboxMessages",
            column: "EventId",
            unique: true
        );
        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_ProcessedAt_NextRetryAt",
            table: "OutboxMessages",
            columns: new[] { "ProcessedAt", "NextRetryAt" }
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "OutboxMessages");
        migrationBuilder.DropTable(name: "ProcessedMessages");
    }
}
