using VerticalSlices.Orders;

namespace VerticalSlices.Features.PlaceOrder;

// Everything placing an order does, in one place: no service layer or repository shared with other features.
public class PlaceOrderHandler(OrderStore store)
{
    public Order Handle(PlaceOrderRequest request)
    {
        var order = new Order(Guid.NewGuid(), request.CustomerId, request.Total, OrderStatus.Placed);
        store.Save(order);
        return order;
    }
}
