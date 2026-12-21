using Microsoft.EntityFrameworkCore.Migrations;

namespace MiniOrderManagement.Infrastructure.Migrations;

public partial class InitialPhase1 : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateTable(
            "Orders",
            t => new
            {
                Id = t.Column<Guid>(),
                OrderCode = t.Column<string>(maxLength: 30),
                CustomerName = t.Column<string>(maxLength: 200),
                CustomerEmail = t.Column<string>(maxLength: 320),
                Status = t.Column<string>(maxLength: 30),
                TotalAmount = t.Column<decimal>(type: "numeric(18,2)"),
                CreatedAt = t.Column<DateTimeOffset>(),
                UpdatedAt = t.Column<DateTimeOffset>(),
            },
            constraints: t => t.PrimaryKey("PK_Orders", x => x.Id)
        );
        m.CreateTable(
            "Products",
            t => new
            {
                Id = t.Column<Guid>(),
                Name = t.Column<string>(maxLength: 200),
                Sku = t.Column<string>(maxLength: 50),
                Price = t.Column<decimal>(type: "numeric(18,2)"),
                StockQuantity = t.Column<int>(),
                IsActive = t.Column<bool>(),
                CreatedAt = t.Column<DateTimeOffset>(),
                UpdatedAt = t.Column<DateTimeOffset>(),
            },
            constraints: t => t.PrimaryKey("PK_Products", x => x.Id)
        );
        m.CreateTable(
            "OrderItems",
            t => new
            {
                Id = t.Column<Guid>(),
                OrderId = t.Column<Guid>(),
                ProductId = t.Column<Guid>(),
                ProductName = t.Column<string>(maxLength: 200),
                UnitPrice = t.Column<decimal>(type: "numeric(18,2)"),
                Quantity = t.Column<int>(),
                LineTotal = t.Column<decimal>(type: "numeric(18,2)"),
            },
            constraints: t =>
            {
                t.PrimaryKey("PK_OrderItems", x => x.Id);
                t.ForeignKey(
                    "FK_OrderItems_Orders_OrderId",
                    x => x.OrderId,
                    "Orders",
                    "Id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );
        m.CreateIndex("IX_Orders_OrderCode", "Orders", "OrderCode", unique: true);
        m.CreateIndex("IX_OrderItems_OrderId", "OrderItems", "OrderId");
        m.CreateIndex("IX_Products_Sku", "Products", "Sku", unique: true);
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("OrderItems");
        m.DropTable("Products");
        m.DropTable("Orders");
    }
}
