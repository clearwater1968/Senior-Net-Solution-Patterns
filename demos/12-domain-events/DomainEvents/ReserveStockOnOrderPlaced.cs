namespace DomainEvents;

// Reacts to OrderPlaced by reserving stock. It changes tracked entities and never saves:
// the save that dispatched the event writes these changes together with the order.
public sealed class ReserveStockOnOrderPlaced(OrderingDbContext db) : IDomainEventHandler<OrderPlaced>
{
    public async Task Handle(OrderPlaced domainEvent, CancellationToken ct)
    {
        foreach (var line in domainEvent.Lines)
        {
            // No stock row means nothing to reserve: report it as out of stock, with 0 available.
            var stock = await db.StockItems.FindAsync([line.ProductId], ct)
                ?? throw new OutOfStockException(line.ProductId, line.Quantity, available: 0);
            stock.Reserve(line.Quantity);
        }
    }
}
