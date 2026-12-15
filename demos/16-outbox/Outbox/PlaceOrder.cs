using System.Text.Json;

namespace Outbox;

// Places an order and records the OrderPlaced event it owes. It never talks to the broker: the relay does that later.
public sealed class PlaceOrder(OrderingDbContext db)
{
    public async Task<OrderPlaced> PlaceAsync(decimal total, CancellationToken ct)
    {
        var order = new Order(Guid.NewGuid(), total);
        var orderPlaced = new OrderPlaced(MessageId: Guid.NewGuid(), order.Id, total);

        db.Orders.Add(order);
        db.OutboxMessages.Add(new OutboxMessage(
            orderPlaced.MessageId, nameof(OrderPlaced), JsonSerializer.Serialize(orderPlaced), DateTimeOffset.UtcNow));

        // PATTERN: one SaveChangesAsync, so one transaction: the order and its event are committed together or not at all.
        // A crash after this line can't lose the event, because the database now remembers it.
        await db.SaveChangesAsync(ct);
        return orderPlaced;
    }
}
