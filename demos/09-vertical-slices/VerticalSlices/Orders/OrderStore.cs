using System.Collections.Concurrent;

// Shared by every slice: the only code slices may both depend on. Enforced by ProofTests.
namespace VerticalSlices.Orders;

// An in-memory stand-in for the orders table, registered as a singleton so every request sees the same orders.
public class OrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public void Save(Order order) => _orders[order.Id] = order;

    public Order? Find(Guid id) => _orders.GetValueOrDefault(id);
}
