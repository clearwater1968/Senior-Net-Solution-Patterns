using VerticalSlices.Orders;

namespace VerticalSlices.Features.CancelOrder;

public class CancelOrderHandler(OrderStore store)
{
    // Returns false when there is no such order, so the endpoint can answer 404.
    public bool Handle(CancelOrderRequest request)
    {
        if (store.Find(request.OrderId) is not { } order)
            return false;

        store.Save(order with { Status = OrderStatus.Cancelled });
        return true;
    }
}
