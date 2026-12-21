using MiniOrderManagement.Domain.Messaging;

namespace MiniOrderManagement.UnitTests;

public sealed class OutboxMessageTests
{
    [Fact]
    public void FailedPublish_ReleasesLeaseAndSchedulesRetry()
    {
        var occurredAt = DateTimeOffset.UtcNow;
        var retryAt = occurredAt.AddSeconds(2);
        var message = new OutboxMessage(
            Guid.NewGuid(),
            "OrderCreated",
            "order.events",
            "order.created",
            "{}",
            occurredAt
        );
        message.Claim(Guid.NewGuid(), occurredAt.AddMinutes(1));

        message.MarkFailed("broker unavailable", retryAt);

        Assert.Equal(1, message.RetryCount);
        Assert.Equal(retryAt, message.NextRetryAt);
        Assert.Null(message.LockId);
        Assert.Null(message.LockedUntil);
    }

    [Fact]
    public void SuccessfulPublish_MarksProcessedAndReleasesLease()
    {
        var occurredAt = DateTimeOffset.UtcNow;
        var processedAt = occurredAt.AddSeconds(1);
        var message = new OutboxMessage(
            Guid.NewGuid(),
            "OrderCreated",
            "order.events",
            "order.created",
            "{}",
            occurredAt
        );
        message.Claim(Guid.NewGuid(), occurredAt.AddMinutes(1));

        message.MarkProcessed(processedAt);

        Assert.Equal(processedAt, message.ProcessedAt);
        Assert.Null(message.Error);
        Assert.Null(message.LockId);
        Assert.Null(message.LockedUntil);
    }
}
