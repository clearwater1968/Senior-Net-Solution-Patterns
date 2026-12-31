using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace DeadLetterQueue;

// Adapted from NotifyCustomerOnOrderPlaced in demos/19-pub-sub, which has no answer to a message that fails.
// A plain class, not a hosted service: a real app would start it from a BackgroundService.
public class OrderPlacedConsumer(IOrderPlacedHandler handler)
{
    public async Task StartAsync(IChannel channel, string queue, CancellationToken ct)
    {
        // One unacknowledged message at a time: the next one is sent when this one is acked or rejected.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                // Inside the try, so a body that can't be read is rejected like any other failure.
                var orderPlaced = JsonSerializer.Deserialize<OrderPlaced>(delivery.Body.Span)!;
                await handler.HandleAsync(orderPlaced, delivery.CancellationToken);
            }
            catch
            {
                // A real consumer logs the exception here: the dead-letter headers say that the limit was reached, not why.
                // PATTERN: reject, not nack. Both put the message back, but since RabbitMQ 4.3 a nack doesn't count as a failed
                // attempt, so the message would never reach the limit and would come back without end.
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: true, delivery.CancellationToken);
                return;
            }

            // Ack only after handling: a crash before this line means RabbitMQ delivers the message again (pattern #17).
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, delivery.CancellationToken);
        };
        await channel.BasicConsumeAsync(queue, autoAck: false, consumer, ct);
    }
}
