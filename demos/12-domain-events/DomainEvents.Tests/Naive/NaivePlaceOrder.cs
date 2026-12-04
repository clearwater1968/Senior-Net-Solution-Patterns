namespace DomainEvents.Tests.Naive;

// Placing an order the obvious way: save the order, then reserve its stock and save again.
// Same model and DbContext as the demo, but the order raises no OrderPlaced: the caller does both steps.
public sealed class NaivePlaceOrder(OrderingDbContext db)
{
    public async Task Handle(Guid orderId, string productId, Quantity quantity, CancellationToken ct)
    {
        var order = new Order(orderId);
        order.AddLine(productId, quantity);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct); // the order is in the database from here on

        // No stock row means nothing to reserve: report it as out of stock, with 0 available.
        var stock = await db.StockItems.FindAsync([productId], ct)
            ?? throw new OutOfStockException(productId, quantity, available: 0);
        stock.Reserve(quantity); // throws when there isn't enough, after the order is saved
        await db.SaveChangesAsync(ct);
    }
}
