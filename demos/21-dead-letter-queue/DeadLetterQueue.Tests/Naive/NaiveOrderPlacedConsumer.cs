using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace DeadLetterQueue.Tests.Naive;

// "It failed, so put it back and try again": fine for a short outage, endless for a message that can never succeed.
public class NaiveOrderPlacedConsumer(IOrderPlacedHandler handler)
{
    public async Task StartAsync(IChannel channel, string queue, CancellationToken ct)
    {
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var orderPlaced = JsonSerializer.Deserialize<OrderPlaced>(delivery.Body.Span)!;
                await handler.HandleAsync(orderPlaced, delivery.CancellationToken);
            }
            catch
            {
                // The message goes back to the front of the queue and is the next one delivered.
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, delivery.CancellationToken);
                return;
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, delivery.CancellationToken);
        };
        await channel.BasicConsumeAsync(queue, autoAck: false, consumer, ct);
    }
}
