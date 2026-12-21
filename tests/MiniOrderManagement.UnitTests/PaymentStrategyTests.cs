using Microsoft.Extensions.Logging.Abstractions;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Payments;
using MiniOrderManagement.Infrastructure.Payments;

namespace MiniOrderManagement.UnitTests;

public sealed class PaymentStrategyTests
{
    public static TheoryData<IPaymentStrategy, PaymentMethod> Strategies =>
        new()
        {
            { new CashOnDeliveryStrategy(), PaymentMethod.CashOnDelivery },
            { new BankTransferStrategy(), PaymentMethod.BankTransfer },
            { new EWalletStrategy(), PaymentMethod.EWallet },
        };

    [Theory]
    [MemberData(nameof(Strategies))]
    public async Task Strategy_ReturnsSuccessForItsMethod(
        IPaymentStrategy strategy,
        PaymentMethod expectedMethod
    )
    {
        var result = await strategy.PayAsync(
            new PaymentRequest(Guid.NewGuid(), "ORD-1", 100m, "ada@example.com"),
            CancellationToken.None
        );

        Assert.Equal(expectedMethod, strategy.Method);
        Assert.True(result.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(result.TransactionReference));
    }

    [Fact]
    public void Factory_SelectsMatchingStrategy()
    {
        IPaymentStrategy[] strategies =
        [
            new CashOnDeliveryStrategy(),
            new BankTransferStrategy(),
            new EWalletStrategy(),
        ];
        var factory = new PaymentStrategyFactory(strategies);

        Assert.IsType<BankTransferStrategy>(factory.Get(PaymentMethod.BankTransfer));
    }

    [Fact]
    public async Task LoggingDecorator_DoesNotChangeBusinessResult()
    {
        var inner = new CashOnDeliveryStrategy();
        var decorator = new LoggingPaymentStrategy(
            inner,
            NullLogger<LoggingPaymentStrategy>.Instance
        );
        var request = new PaymentRequest(Guid.NewGuid(), "ORD-1", 100m, "ada@example.com");

        var expected = await inner.PayAsync(request, CancellationToken.None);
        var actual = await decorator.PayAsync(request, CancellationToken.None);

        Assert.Equal(expected, actual);
    }
}
