using Microsoft.EntityFrameworkCore.Migrations;

namespace MiniOrderManagement.Infrastructure.Migrations;

public partial class AddPayments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                Id = table.Column<Guid>(),
                OrderId = table.Column<Guid>(),
                Method = table.Column<string>(maxLength: 30),
                Status = table.Column<string>(maxLength: 30),
                Amount = table.Column<decimal>(type: "numeric(18,2)"),
                TransactionReference = table.Column<string>(maxLength: 100, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(),
                UpdatedAt = table.Column<DateTimeOffset>(),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", x => x.Id);
                table.ForeignKey(
                    "FK_Payments_Orders_OrderId",
                    x => x.OrderId,
                    "Orders",
                    "Id",
                    onDelete: ReferentialAction.Restrict
                );
            }
        );
        migrationBuilder.CreateIndex(
            name: "IX_Payments_OrderId",
            table: "Payments",
            column: "OrderId",
            unique: true,
            filter: "\"Status\" = 'Completed'"
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "Payments");
}
