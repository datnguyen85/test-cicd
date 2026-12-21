namespace MiniOrderManagement.Domain.Messaging;

public sealed class OutboxMessage
{
    private OutboxMessage() { }

    public OutboxMessage(
        Guid eventId,
        string type,
        string exchange,
        string routingKey,
        string payload,
        DateTimeOffset occurredAt
    )
    {
        Id = Guid.NewGuid();
        EventId = eventId;
        Type = type;
        Exchange = exchange;
        RoutingKey = routingKey;
        Payload = payload;
        OccurredAt = occurredAt;
        NextRetryAt = occurredAt;
    }

    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Exchange { get; private set; } = string.Empty;
    public string RoutingKey { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }
    public DateTimeOffset NextRetryAt { get; private set; }
    public Guid? LockId { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }

    public void Claim(Guid lockId, DateTimeOffset lockedUntil)
    {
        LockId = lockId;
        LockedUntil = lockedUntil;
    }

    public void MarkProcessed(DateTimeOffset now)
    {
        ProcessedAt = now;
        Error = null;
        LockId = null;
        LockedUntil = null;
    }

    public void MarkFailed(string error, DateTimeOffset nextRetryAt)
    {
        Error = error.Length <= 2000 ? error : error[..2000];
        RetryCount++;
        NextRetryAt = nextRetryAt;
        LockId = null;
        LockedUntil = null;
    }
}
