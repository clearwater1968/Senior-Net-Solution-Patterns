using System.Reflection;
using PubSub.Inventory;
using PubSub.Notifications;
using PubSub.Ordering;
using PubSub.Tests.Naive;
using RabbitMQ.Client;
using Xunit;

namespace PubSub.Tests;

public class ProofTests(RabbitMqFixture rabbitMq) : IClassFixture<RabbitMqFixture>
{
    // Generous for a local broker (delivery takes ~100 ms); a lost message fails the test instead of hanging it.
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task Without_pub_sub_ordering_must_know_every_subscriber()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = await rabbitMq.CreateConnectionAsync(ct);
        var exchange = await DeclareOwnExchangeAsync(connection, ct);

        // Inventory is subscribed and ready, but the naive Ordering never goes through the broker.
        await using var inventoryChannel = await connection.CreateChannelAsync(cancellationToken: ct);
        var inventory = new ReserveStockOnOrderPlaced();
        await inventory.StartAsync(inventoryChannel, exchange, ct);

        var notificationSender = new NaiveNotificationSender();
        var orderId = await new NaivePlaceOrder(notificationSender).PlaceAsync(ct);

        // Notifications heard, because Ordering called it by name. Inventory heard nothing: nothing was published,
        // so there is no message in flight to wait for.
        Assert.Equal([orderId], notificationSender.ConfirmationsSent);
        Assert.False(inventory.Received.IsCompleted);

        // To tell Inventory too, NaivePlaceOrder would need a second constructor parameter: Ordering changes for every subscriber.
        Assert.Contains(typeof(NaiveNotificationSender), DependenciesOf(typeof(NaivePlaceOrder)));
    }

    [Fact]
    public async Task With_pub_sub_a_second_subscriber_needs_no_change_in_ordering()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = await rabbitMq.CreateConnectionAsync(ct);
        var exchange = await DeclareOwnExchangeAsync(connection, ct);

        // Subscribers start first: a fanout exchange drops a message that no queue is bound for yet.
        await using var notificationsChannel = await connection.CreateChannelAsync(cancellationToken: ct);
        var notifications = new NotifyCustomerOnOrderPlaced();
        await notifications.StartAsync(notificationsChannel, exchange, ct);

        await using var inventoryChannel = await connection.CreateChannelAsync(cancellationToken: ct);
        var inventory = new ReserveStockOnOrderPlaced();
        await inventory.StartAsync(inventoryChannel, exchange, ct);

        await using var orderingChannel = await connection.CreateChannelAsync(cancellationToken: ct);
        var placed = await new PlaceOrder(orderingChannel, exchange).PlaceAsync(total: 129.90m, ct);

        var heardByNotifications = await notifications.Received.WaitAsync(DeliveryTimeout, ct);
        var heardByInventory = await inventory.Received.WaitAsync(DeliveryTimeout, ct);
        Assert.Equal(placed, heardByNotifications);
        Assert.Equal(placed.MessageId, heardByInventory.MessageId);
        Assert.Equal(placed.OrderId, heardByInventory.OrderId);

        // Inventory was added with no change in Ordering: no Ordering type mentions a subscriber's type.
        var orderingTypes = typeof(PlaceOrder).Assembly.GetTypes().Where(type => type.Namespace == "PubSub.Ordering").ToList();
        Assert.Contains(typeof(PlaceOrder), orderingTypes);
        Assert.DoesNotContain(
            orderingTypes.SelectMany(DependenciesOf),
            dependency => dependency.Namespace is "PubSub.Notifications" or "PubSub.Inventory");
    }

    // Each test gets its own exchange, so one test never hears another test's orders.
    private static async Task<string> DeclareOwnExchangeAsync(IConnection connection, CancellationToken ct)
    {
        var exchange = $"order-placed-{Guid.NewGuid()}";
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(exchange, ExchangeType.Fanout, cancellationToken: ct);
        return exchange;
    }

    // What a type can talk to: its constructor parameters, fields, properties and method parameters.
    private static IEnumerable<Type> DependenciesOf(Type type)
    {
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        return type.GetConstructors(declared).SelectMany(ctor => ctor.GetParameters()).Select(parameter => parameter.ParameterType)
            .Concat(type.GetFields(declared).Select(field => field.FieldType))
            .Concat(type.GetProperties(declared).Select(property => property.PropertyType))
            .Concat(type.GetMethods(declared).SelectMany(method => method.GetParameters()).Select(parameter => parameter.ParameterType));
    }
}
