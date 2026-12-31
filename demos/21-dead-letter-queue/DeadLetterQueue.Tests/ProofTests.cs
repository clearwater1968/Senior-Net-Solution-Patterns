using System.Text;
using System.Text.Json;
using DeadLetterQueue.Tests.Naive;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Xunit;

namespace DeadLetterQueue.Tests;

public class ProofTests(RabbitMqFixture rabbitMq) : IClassFixture<RabbitMqFixture>
{
    // Only a test that is about to fail waits this long.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // Each test gets its own queue, so one test never sees another test's messages.
    private readonly string _queue = $"notifications-{Guid.NewGuid()}";
    private readonly FakeOrderPlacedHandler _handler = new();

    // Completes with the first message that arrives in the dead-letter queue.
    private readonly TaskCompletionSource<DeadLetter> _firstDeadLetter = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // Completes only when a consumer breaks. Every wait below watches it.
    private readonly TaskCompletionSource _consumerBroke = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_dead_letter_queue_one_bad_message_blocks_the_good_one()
    {
        await using var connection = await rabbitMq.CreateConnectionAsync(Ct);
        await using var channel = await OpenConsumerChannelAsync(connection);

        // A plain quorum queue: no limit of its own, so RabbitMQ's default of 20 applies, and no dead-letter queue.
        await channel.QueueDeclareAsync(
            _queue, durable: true, exclusive: false, autoDelete: false,
            new Dictionary<string, object?> { [Headers.XQueueType] = "quorum" }, cancellationToken: Ct);

        var bad = NewOrderPlaced();
        var good = NewOrderPlaced();
        _handler.FailFor(bad.OrderId, FakeOrderPlacedHandler.Always);
        var firstAttempts = _handler.FirstAttemptsAsync(50);
        await PublishAsync(connection, bad, good);

        await new NaiveOrderPlacedConsumer(_handler).StartAsync(channel, _queue, Ct);

        // The proof: all 50 attempts went to the bad message. That is well past 20, so nack never reaches the default limit.
        // For the same reason a dead-letter queue alone wouldn't help this consumer: it also has to reject.
        Assert.Equal(Enumerable.Repeat(bad.OrderId, 50), await WaitForAsync(firstAttempts));

        // Only the bad message was in the way: as soon as it can be handled, the good one follows.
        _handler.FailFor(bad.OrderId, times: 0);
        await WaitForAsync(_handler.HandledAsync(good.OrderId));
    }

    [Fact]
    public async Task With_dead_letter_queue_a_bad_message_is_set_aside_and_the_good_one_gets_through()
    {
        await using var connection = await rabbitMq.CreateConnectionAsync(Ct);
        await using var channel = await OpenConsumerChannelAsync(connection);
        await NotificationQueue.DeclareAsync(channel, _queue, Ct);
        await StartDeadLetterReaderAsync(connection);

        var bad = NewOrderPlaced();
        var good = NewOrderPlaced();
        _handler.FailFor(bad.OrderId, FakeOrderPlacedHandler.Always);
        await PublishAsync(connection, bad, good);

        await new OrderPlacedConsumer(_handler).StartAsync(channel, _queue, Ct);

        await WaitForAsync(_handler.HandledAsync(good.OrderId));
        var deadLetter = await WaitForAsync(_firstDeadLetter.Task);

        // Three attempts at the bad message, then the good one. The bad one has left the queue, so no fourth attempt can follow.
        Assert.Equal([bad.OrderId, bad.OrderId, bad.OrderId, good.OrderId], _handler.Attempts);
        Assert.Equal(bad.MessageId.ToString(), deadLetter.MessageId);
        Assert.Equal("delivery_limit", deadLetter.Reason);
    }

    [Fact]
    public async Task With_dead_letter_queue_a_message_that_fails_once_is_retried_and_handled()
    {
        await using var connection = await rabbitMq.CreateConnectionAsync(Ct);
        await using var channel = await OpenConsumerChannelAsync(connection);
        await NotificationQueue.DeclareAsync(channel, _queue, Ct);
        await StartDeadLetterReaderAsync(connection);

        var flaky = NewOrderPlaced();
        _handler.FailFor(flaky.OrderId, times: 1);
        await PublishAsync(connection, flaky);

        await new OrderPlacedConsumer(_handler).StartAsync(channel, _queue, Ct);

        await WaitForAsync(_handler.HandledAsync(flaky.OrderId));

        // An empty dead-letter queue proves nothing yet: a message could still be on its way. So a second message, which
        // always fails, follows the first through the same queue. It is the first one to arrive among the dead letters,
        // so the retried message never went there.
        var bad = NewOrderPlaced();
        _handler.FailFor(bad.OrderId, FakeOrderPlacedHandler.Always);
        await PublishAsync(connection, bad);

        var deadLetter = await WaitForAsync(_firstDeadLetter.Task);
        Assert.Equal(bad.MessageId.ToString(), deadLetter.MessageId);

        // Two attempts at the retried message, and none after it was handled.
        Assert.Equal([flaky.OrderId, flaky.OrderId, bad.OrderId, bad.OrderId, bad.OrderId], _handler.Attempts);
    }

    private static OrderPlaced NewOrderPlaced() => new(MessageId: Guid.NewGuid(), OrderId: Guid.NewGuid(), Total: 129.90m);

    // Waits for the broker to confirm each message, so all of them are in the queue, in this order, when this returns.
    private async Task PublishAsync(IConnection connection, params OrderPlaced[] messages)
    {
        var confirms = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(confirms, Ct);
        foreach (var message in messages)
        {
            var properties = new BasicProperties { MessageId = message.MessageId.ToString(), ContentType = "application/json" };
            var body = JsonSerializer.SerializeToUtf8Bytes(message);
            await channel.BasicPublishAsync(exchange: "", routingKey: _queue, mandatory: true, properties, body, Ct);
        }
    }

    // Reads the dead-letter queue with a consumer of its own.
    private async Task StartDeadLetterReaderAsync(IConnection connection)
    {
        var channel = await OpenConsumerChannelAsync(connection); // closed together with the connection
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) =>
        {
            // The client hands over a text header as bytes.
            var reason = Encoding.UTF8.GetString((byte[])delivery.BasicProperties.Headers!["x-first-death-reason"]!);
            _firstDeadLetter.TrySetResult(new DeadLetter(delivery.BasicProperties.MessageId, reason));
            return Task.CompletedTask;
        };
        await channel.BasicConsumeAsync($"{_queue}.dead", autoAck: true, consumer, Ct);
    }

    private record DeadLetter(string? MessageId, string Reason);

    // RabbitMQ.Client catches an exception thrown in a consumer callback and only raises an event. Without these two
    // handlers, a broken consumer would look like a message that never arrives.
    private async Task<IChannel> OpenConsumerChannelAsync(IConnection connection)
    {
        var channel = await connection.CreateChannelAsync(cancellationToken: Ct);
        channel.CallbackExceptionAsync += (_, e) =>
        {
            _consumerBroke.TrySetException(e.Exception);
            return Task.CompletedTask;
        };
        channel.ChannelShutdownAsync += (_, e) =>
        {
            _consumerBroke.TrySetException(new InvalidOperationException($"The channel was closed: {e}"));
            return Task.CompletedTask;
        };
        return channel;
    }

    private async Task WaitForAsync(Task expected)
    {
        var first = await Task.WhenAny(expected, _consumerBroke.Task).WaitAsync(Timeout, Ct);
        await first; // throws here when the consumer broke
    }

    private async Task<T> WaitForAsync<T>(Task<T> expected)
    {
        await WaitForAsync((Task)expected);
        return await expected;
    }
}
