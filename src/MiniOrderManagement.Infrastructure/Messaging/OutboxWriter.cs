using System.Text.Json;
using MiniOrderManagement.Application.Messaging;
using MiniOrderManagement.Domain.Messaging;

namespace MiniOrderManagement.Infrastructure.Messaging;

internal sealed class OutboxWriter(AppDbContext db) : IOutboxWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(
        JsonSerializerDefaults.Web
    );

    public void Add<TEvent>(TEvent integrationEvent, string exchange, string routingKey)
        where TEvent : IIntegrationEvent
    {
        db.OutboxMessages.Add(
            new OutboxMessage(
                integrationEvent.EventId,
                typeof(TEvent).Name,
                exchange,
                routingKey,
                JsonSerializer.Serialize(integrationEvent, SerializerOptions),
                integrationEvent.OccurredAt
            )
        );
    }
}
