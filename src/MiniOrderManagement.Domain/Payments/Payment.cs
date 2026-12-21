namespace MiniOrderManagement.Domain.Payments;

public enum PaymentMethod
{
    CashOnDelivery,
    BankTransfer,
    EWallet,
}

public enum PaymentStatus
{
    Pending,
    Completed,
    Failed,
}

public sealed class Payment
{
    private Payment() { }

    public Payment(
        Guid orderId,
        PaymentMethod method,
        decimal amount,
        bool succeeded,
        string? transactionReference,
        DateTimeOffset now
    )
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order id is required.", nameof(orderId));
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Id = Guid.NewGuid();
        OrderId = orderId;
        Method = method;
        Amount = amount;
        Status = succeeded ? PaymentStatus.Completed : PaymentStatus.Failed;
        TransactionReference = transactionReference;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public PaymentMethod Method { get; private set; }
    public PaymentStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public string? TransactionReference { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}
