namespace Outbox;

// An event waiting to be published, saved in the same database (and transaction) as the order it came from.
// Id is the event's MessageId, so the relay publishes it under the same ID every time it tries.
public sealed class OutboxMessage(Guid id, string type, string payload, DateTimeOffset occurredAt)
{
    public Guid Id { get; private set; } = id;
    public string Type { get; private set; } = type;
    public string Payload { get; private set; } = payload; // the event as JSON, stored as jsonb
    public DateTimeOffset OccurredAt { get; private set; } = occurredAt;
    public DateTimeOffset? ProcessedAt { get; set; } // null until the relay has published it
}
