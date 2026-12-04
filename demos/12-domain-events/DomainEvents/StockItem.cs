namespace DomainEvents;

// Inventory's side: how many of a product can still be promised to an order.
public sealed class StockItem(string productId, int available)
{
    public string ProductId { get; private set; } = productId;

    public int Available { get; private set; } = available;

    public void Reserve(Quantity quantity)
    {
        if (quantity.Value > Available)
            throw new OutOfStockException(ProductId, quantity, Available);

        Available -= quantity.Value;
    }
}

public sealed class OutOfStockException(string productId, Quantity requested, int available)
    : Exception($"Cannot reserve {requested} of {productId}: only {available} in stock.");
