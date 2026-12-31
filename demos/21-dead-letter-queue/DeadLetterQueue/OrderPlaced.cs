// Copied from demos/19-pub-sub.
namespace DeadLetterQueue;

// The integration event Ordering publishes and Notifications handles.
// MessageId identifies this one message, so a handler can spot a redelivery (pattern #17).
public record OrderPlaced(Guid MessageId, Guid OrderId, decimal Total);
