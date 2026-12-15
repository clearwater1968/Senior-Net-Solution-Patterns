using System.Text.Json;
using RabbitMQ.Client;

namespace PubSub.Ordering;

// Ordering knows the exchange's name and nothing about who listens to it.
public class PlaceOrder(IChannel channel, string exchange)
{
    public async Task<OrderPlaced> PlaceAsync(decimal total, CancellationToken ct)
    {
        // A real Ordering would save the order here; this demo keeps only the publish.
        var orderPlaced = new OrderPlaced(MessageId: Guid.NewGuid(), OrderId: Guid.NewGuid(), total);

        var properties = new BasicProperties
        {
            MessageId = orderPlaced.MessageId.ToString(),
            ContentType = "application/json",
        };
        var body = JsonSerializer.SerializeToUtf8Bytes(orderPlaced);

        // PATTERN: publish to an exchange, not to a known consumer: the broker copies the message to every bound queue,
        // so a new subscriber is a new binding, not a change here. No publisher confirms, so a lost publish goes unnoticed (#16).
        await channel.BasicPublishAsync(exchange, routingKey: "", mandatory: false, properties, body, ct);
        return orderPlaced;
    }
}
