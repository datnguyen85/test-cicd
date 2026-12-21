namespace MiniOrderManagement.Domain.Messaging;

public sealed class ProcessedMessage
{
    private ProcessedMessage() { }

    public ProcessedMessage(string consumerName, Guid eventId, DateTimeOffset processedAt)
    {
        ConsumerName = consumerName;
        EventId = eventId;
        ProcessedAt = processedAt;
    }

    public string ConsumerName { get; private set; } = string.Empty;
    public Guid EventId { get; private set; }
    public DateTimeOffset ProcessedAt { get; private set; }
}
