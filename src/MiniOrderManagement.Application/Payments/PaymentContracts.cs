using MiniOrderManagement.Domain.Payments;

namespace MiniOrderManagement.Application.Payments;

public sealed record PayOrderRequest(PaymentMethod Method);

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    PaymentMethod Method,
    PaymentStatus Status,
    decimal Amount,
    string? TransactionReference,
    DateTimeOffset CreatedAt
);

public sealed record PaymentRequest(
    Guid OrderId,
    string OrderCode,
    decimal Amount,
    string CustomerEmail
);

public sealed record PaymentResult(bool Succeeded, string? TransactionReference, string? Error)
{
    public static PaymentResult Success(string transactionReference) =>
        new(true, transactionReference, null);

    public static PaymentResult Failure(string error) => new(false, null, error);
}

public interface IPaymentStrategy
{
    PaymentMethod Method { get; }

    Task<PaymentResult> PayAsync(PaymentRequest request, CancellationToken cancellationToken);
}

public interface IPaymentStrategyFactory
{
    IPaymentStrategy Get(PaymentMethod method);
}

public interface IPaymentService
{
    Task<PaymentResponse> PayAsync(
        Guid orderId,
        PayOrderRequest request,
        CancellationToken cancellationToken
    );
}

public interface IOrderCodeGenerator
{
    string Create(DateTimeOffset now);
}
