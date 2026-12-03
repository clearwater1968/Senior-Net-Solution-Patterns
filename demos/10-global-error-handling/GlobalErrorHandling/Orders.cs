using System.Collections.Concurrent;

namespace GlobalErrorHandling;

public record PlaceOrder(string CustomerId, string ProductId, int Quantity);

public record Order(Guid Id, string CustomerId, string ProductId, int Quantity);

public interface IOrderStore
{
    Order Add(PlaceOrder request);
}

public class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public Order Add(PlaceOrder request)
    {
        var order = new Order(Guid.NewGuid(), request.CustomerId, request.ProductId, request.Quantity);
        _orders[order.Id] = order;
        return order;
    }
}
