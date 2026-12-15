using System.Text.Json;

namespace Outbox.Tests.Naive;

// The obvious version: save the order, then publish. Two writes to two systems with no transaction across them,
// so a crash in between leaves an order that exists and an event that never will.
public sealed class NaivePlaceOrder(OrderingDbContext db, IMessagePublisher publisher)
{
    public async Task<Guid> PlaceAsync(decimal total, CancellationToken ct)
    {
        var order = new Order(Guid.NewGuid(), total);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        var orderPlaced = new OrderPlaced(MessageId: Guid.NewGuid(), order.Id, total);
        await publisher.PublishAsync(nameof(OrderPlaced), JsonSerializer.Serialize(orderPlaced), orderPlaced.MessageId, ct);
        return order.Id;
    }
}
