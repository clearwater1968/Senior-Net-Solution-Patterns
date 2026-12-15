namespace Idempotency;

// One row per message Notifications has handled. MessageId is the primary key, so a second row
// for the same message cannot exist.
public sealed record ProcessedMessage(Guid MessageId, DateTimeOffset ProcessedAt);
