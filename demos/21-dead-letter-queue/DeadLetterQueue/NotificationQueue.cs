using RabbitMQ.Client;

namespace DeadLetterQueue;

// The queue Notifications reads, and the dead-letter queue next to it.
public static class NotificationQueue
{
    // The first attempt plus two retries: the third failure is one more than the limit allows.
    private const int DeliveryLimit = 2;

    public static async Task DeclareAsync(IChannel channel, string name, CancellationToken ct)
    {
        var deadLetterQueue = $"{name}.dead";
        await channel.QueueDeclareAsync(
            deadLetterQueue, durable: true, exclusive: false, autoDelete: false,
            new Dictionary<string, object?> { [Headers.XQueueType] = "quorum" }, cancellationToken: ct);

        await channel.QueueDeclareAsync(
            name, durable: true, exclusive: false, autoDelete: false,
            new Dictionary<string, object?>
            {
                [Headers.XQueueType] = "quorum", // a classic queue has no delivery limit

                // PATTERN: the broker counts the failed attempts, so the consumer doesn't have to. Past the limit it moves the
                // message to the dead-letter queue, and the one behind it gets through.
                ["x-delivery-limit"] = DeliveryLimit,
                [Headers.XDeadLetterExchange] = "", // the default exchange routes to the queue named by the routing key
                [Headers.XDeadLetterRoutingKey] = deadLetterQueue,
            },
            cancellationToken: ct);
    }
}
