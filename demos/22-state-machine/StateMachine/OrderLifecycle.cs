namespace StateMachine;

// The whole life of an order on one screen: a move that is not in the table can't happen.
public static class OrderLifecycle
{
    // PATTERN: one table lists every allowed move, so a forgotten rule refuses a move instead of letting it through.
    private static readonly Dictionary<(OrderStatus From, OrderAction Action), OrderStatus> Moves = new()
    {
        [(OrderStatus.Placed, OrderAction.Confirm)] = OrderStatus.Confirmed,
        [(OrderStatus.Placed, OrderAction.Cancel)] = OrderStatus.Cancelled,
        [(OrderStatus.Confirmed, OrderAction.Ship)] = OrderStatus.Shipped,
        [(OrderStatus.Confirmed, OrderAction.Cancel)] = OrderStatus.Cancelled,
        [(OrderStatus.Shipped, OrderAction.Deliver)] = OrderStatus.Delivered,
    };

    public static OrderStatus Next(OrderStatus from, OrderAction action) =>
        Moves.TryGetValue((from, action), out var to)
            ? to
            : throw new DomainException(
                "order-transition-not-allowed", $"{action} is not allowed while the order is {from}.");
}
