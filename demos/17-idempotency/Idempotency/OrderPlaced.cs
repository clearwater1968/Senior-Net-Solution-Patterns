// Copied from demos/19-pub-sub.
namespace Idempotency;

// The integration event: a fact other services may act on, sent across the broker after the order exists.
// MessageId identifies this one message, so a subscriber can spot a redelivery (pattern #17).
public record OrderPlaced(Guid MessageId, Guid OrderId, decimal Total);
