namespace Outbox;

// The one seam to the broker. With RabbitMQ.Client, an implementation calls BasicPublishAsync as in demo #19,
// with the message ID in the message properties. Tests fake it, so this demo needs no broker.
public interface IMessagePublisher
{
    Task PublishAsync(string type, string payload, Guid messageId, CancellationToken ct);
}
