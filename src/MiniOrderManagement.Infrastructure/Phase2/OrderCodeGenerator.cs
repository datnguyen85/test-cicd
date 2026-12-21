using MiniOrderManagement.Application.Payments;

namespace MiniOrderManagement.Infrastructure.Phase2;

internal sealed class OrderCodeGenerator : IOrderCodeGenerator
{
    public string Create(DateTimeOffset now) =>
        $"ORD-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..30].ToUpperInvariant();
}
