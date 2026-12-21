# Mini Order Management — Phase 3

ASP.NET Core 9 API với PostgreSQL cho Product, Order, tồn kho và thanh toán giả lập.

## Chạy

```powershell
dotnet restore
dotnet ef database update --project src/MiniOrderManagement.Infrastructure --startup-project src/MiniOrderManagement.Api
dotnet run --project src/MiniOrderManagement.Api
dotnet run --project src/MiniOrderManagement.Worker
```

Connection string mặc định ở `appsettings.json`; nên ghi đè bằng `ConnectionStrings__Database` hoặc User Secrets. Swagger chỉ bật trong Development; health check ở `/health`.

## API

- `POST/GET /api/products`, `GET/PUT /api/products/{id}`
- `POST/GET /api/orders`, `GET /api/orders/{id}`
- `POST /api/orders/{id}/cancel`
- `POST /api/orders/{orderId}/payments`

Payment request:

```json
{
  "method": "CashOnDelivery"
}
```

Các giá trị hỗ trợ: `CashOnDelivery`, `BankTransfer`, `EWallet`.

## Kiến trúc Phase 3

- Controller gửi Command/Query qua MediatR và không chứa business logic.
- FluentValidation chạy qua validation pipeline; logging pipeline đo thời gian từng request.
- Payment Strategy tách ba phương thức thanh toán; Factory chọn strategy theo `PaymentMethod`.
- `LoggingPaymentStrategy` là Decorator đo thời gian mà không đổi kết quả nghiệp vụ.
- `OrderCreated`, `OrderCancelled` và `PaymentCompleted` được dispatch trong process sau khi transaction commit.
- `OrderCodeGenerator` là singleton vì stateless và thread-safe. `DbContext` cùng các service nghiệp vụ vẫn là scoped.
- Order/Payment và integration event được lưu vào PostgreSQL trong cùng transaction bằng Outbox Pattern.
- Worker claim batch bằng `FOR UPDATE SKIP LOCKED` cùng lease, hỗ trợ chạy nhiều instance.
- RabbitMQ dùng durable exchange/queue, persistent message và publisher confirms; broker dừng không chặn API.
- Consumer chỉ ACK sau khi transaction ghi `ProcessedMessages` commit. Khóa `(ConsumerName, EventId)` ngăn xử lý trùng.
- Message lỗi retry tối đa 3 lần rồi chuyển vào queue `*.dead` để quan sát.

Giá được lấy từ database. Giảm kho dùng conditional update `StockQuantity >= quantity` trong cùng transaction với Order. Hủy dùng conditional transition `PendingPayment -> Cancelled`, vì vậy chỉ request thắng được hoàn kho. Thanh toán cũng dùng conditional transition để chỉ một request có thể chuyển Order sang `Paid`.

## Test

```powershell
dotnet test MiniOrderManagement.slnx
```

Integration tests dùng PostgreSQL Testcontainers và cần Docker đang chạy.
