using StateMachine.Tests.Naive;
using Xunit;

namespace StateMachine.Tests;

public class ProofTests
{
    [Fact]
    public void Without_state_machine_a_shipped_order_can_be_cancelled()
    {
        var order = new NaiveOrder();
        order.Confirm();
        order.Ship();

        // Nothing objects: the parcel is on its way, and the order now says it was cancelled.
        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void With_state_machine_a_shipped_order_cannot_be_cancelled()
    {
        var order = new Order();
        order.Apply(OrderAction.Confirm);
        order.Apply(OrderAction.Ship);

        var refused = Assert.Throws<DomainException>(() => order.Apply(OrderAction.Cancel));

        Assert.Equal("order-transition-not-allowed", refused.Code);
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Theory]
    [MemberData(nameof(EveryStatusAndAction))]
    public void With_state_machine_only_the_listed_moves_are_allowed(
        OrderStatus from, OrderAction action, OrderStatus? expected)
    {
        var order = OrderIn(from);

        if (expected is { } next)
        {
            order.Apply(action);
            Assert.Equal(next, order.Status);
        }
        else
        {
            var refused = Assert.Throws<DomainException>(() => order.Apply(action));
            Assert.Equal("order-transition-not-allowed", refused.Code);
            Assert.Equal(from, order.Status);
        }
    }

    // All 20 pairs. The five allowed moves are written out again on purpose: read from OrderLifecycle,
    // they would always agree with it, and the test could never fail.
    public static TheoryData<OrderStatus, OrderAction, OrderStatus?> EveryStatusAndAction()
    {
        var pairs = new TheoryData<OrderStatus, OrderAction, OrderStatus?>();
        foreach (var from in Enum.GetValues<OrderStatus>())
        {
            foreach (var action in Enum.GetValues<OrderAction>())
            {
                pairs.Add(from, action, (from, action) switch
                {
                    (OrderStatus.Placed, OrderAction.Confirm) => OrderStatus.Confirmed,
                    (OrderStatus.Placed, OrderAction.Cancel) => OrderStatus.Cancelled,
                    (OrderStatus.Confirmed, OrderAction.Ship) => OrderStatus.Shipped,
                    (OrderStatus.Confirmed, OrderAction.Cancel) => OrderStatus.Cancelled,
                    (OrderStatus.Shipped, OrderAction.Deliver) => OrderStatus.Delivered,
                    _ => null, // refused
                });
            }
        }

        return pairs;
    }

    // Reaches a status the way a real order does. A test-only constructor would be a way around the table.
    private static Order OrderIn(OrderStatus status)
    {
        OrderAction[] steps = status switch
        {
            OrderStatus.Placed => [],
            OrderStatus.Confirmed => [OrderAction.Confirm],
            OrderStatus.Shipped => [OrderAction.Confirm, OrderAction.Ship],
            OrderStatus.Delivered => [OrderAction.Confirm, OrderAction.Ship, OrderAction.Deliver],
            OrderStatus.Cancelled => [OrderAction.Cancel],
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "No known way to reach it."),
        };

        var order = new Order();
        foreach (var step in steps)
            order.Apply(step);

        Assert.Equal(status, order.Status);
        return order;
    }
}
