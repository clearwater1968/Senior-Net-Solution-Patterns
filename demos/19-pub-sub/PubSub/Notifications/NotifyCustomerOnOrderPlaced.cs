using System.Text.Json;
using PubSub.Ordering;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PubSub.Notifications;

// Notifications reacts to OrderPlaced; Ordering doesn't know it exists.
// A plain class, not a hosted service: a real app would start it from a BackgroundService.
public class NotifyCustomerOnOrderPlaced
{
    // RunContinuationsAsynchronously: the awaiting test resumes on its own thread, not inside the consumer callback.
    private readonly TaskCompletionSource<OrderPlaced> _received = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<OrderPlaced> Received => _received.Task;

    public async Task StartAsync(IChannel channel, string exchange, CancellationToken ct)
    {
        // PATTERN: each subscriber binds its own queue to the exchange, so it gets its own copy of every OrderPlaced.
        // Server-named, exclusive and auto-delete: the queue lives as long as this subscriber's connection.
        var queue = await channel.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true, cancellationToken: ct);
        await channel.QueueBindAsync(queue.QueueName, exchange, routingKey: "", cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            // The body's memory belongs to the client and may be reused once this handler returns: read it here.
            var orderPlaced = JsonSerializer.Deserialize<OrderPlaced>(delivery.Body.Span)!;
            // A real handler would email the customer an order confirmation here.

            // Ack only after handling: a crash before this line means RabbitMQ redelivers (at-least-once, pattern #17).
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, delivery.CancellationToken);
            _received.TrySetResult(orderPlaced);
        };
        await channel.BasicConsumeAsync(queue.QueueName, autoAck: false, consumer, ct);
    }
}
