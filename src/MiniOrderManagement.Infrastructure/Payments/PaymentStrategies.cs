using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Payments;

namespace MiniOrderManagement.Infrastructure.Payments;

public sealed class CashOnDeliveryStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.CashOnDelivery;

    public Task<PaymentResult> PayAsync(
        PaymentRequest request,
        CancellationToken cancellationToken
    ) => Task.FromResult(PaymentResult.Success($"COD-{request.OrderCode}"));
}

public sealed class BankTransferStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.BankTransfer;

    public Task<PaymentResult> PayAsync(
        PaymentRequest request,
        CancellationToken cancellationToken
    ) => Task.FromResult(PaymentResult.Success($"BANK-{Guid.NewGuid():N}"));
}

public sealed class EWalletStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.EWallet;

    public Task<PaymentResult> PayAsync(
        PaymentRequest request,
        CancellationToken cancellationToken
    ) => Task.FromResult(PaymentResult.Success($"WALLET-{Guid.NewGuid():N}"));
}

public sealed class LoggingPaymentStrategy(
    IPaymentStrategy inner,
    ILogger<LoggingPaymentStrategy> logger
) : IPaymentStrategy
{
    public PaymentMethod Method => inner.Method;

    public async Task<PaymentResult> PayAsync(
        PaymentRequest request,
        CancellationToken cancellationToken
    )
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            return await inner.PayAsync(request, cancellationToken);
        }
        finally
        {
            logger.LogInformation(
                "Payment strategy {PaymentMethod} for order {OrderId} completed in {ElapsedMilliseconds} ms",
                Method,
                request.OrderId,
                stopwatch.ElapsedMilliseconds
            );
        }
    }
}

internal sealed class PaymentStrategyFactory : IPaymentStrategyFactory
{
    private readonly IReadOnlyDictionary<PaymentMethod, IPaymentStrategy> strategies;

    public PaymentStrategyFactory(IEnumerable<IPaymentStrategy> strategies)
    {
        this.strategies = strategies.ToDictionary(strategy => strategy.Method);
    }

    public IPaymentStrategy Get(PaymentMethod method) =>
        strategies.TryGetValue(method, out var strategy)
            ? strategy
            : throw new AppValidationException($"Unsupported payment method '{method}'.");
}
