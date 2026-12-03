using VerticalSlices.Tests.Naive.Features.PlaceOrder;

namespace VerticalSlices.Tests.Naive.Features.CancelOrder;

// The obvious shortcut: a refund needs the customer and the total, and the place-order slice
// already has a public request type with both, so cancelling reuses it. It compiles and works,
// but now a change to placing an order can break cancelling, and the slices are no longer apart.
public class NaiveCancelOrderHandler
{
    public decimal RefundFor(NaivePlaceOrderRequest placedOrder) => placedOrder.Total;
}
