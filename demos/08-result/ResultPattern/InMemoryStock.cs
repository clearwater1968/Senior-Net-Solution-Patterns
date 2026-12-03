namespace ResultPattern;

// Units on hand per product. A real app reads these from a database; keeping them in memory keeps
// the demo about the error path. Not safe for parallel orders: that is #15 Optimistic concurrency.
public sealed class InMemoryStock(Dictionary<string, int> onHand)
{
    public int? OnHand(string productId) => onHand.TryGetValue(productId, out var units) ? units : null;

    public void Take(string productId, int quantity) => onHand[productId] -= quantity;
}
