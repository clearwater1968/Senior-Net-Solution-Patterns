namespace StateMachine.Tests.Naive;

// The same order written the obvious way: each action is a method that checks the status itself.
// Three of them remember to. Cancel just sets the status, as CancelOrderHandler in
// demos/09-vertical-slices does, and nothing notices.
public sealed class NaiveOrder
{
    public OrderStatus Status { get; private set; } = OrderStatus.Placed;

    public void Confirm()
    {
        if (Status != OrderStatus.Placed)
            throw new InvalidOperationException($"A {Status} order can't be confirmed.");

        Status = OrderStatus.Confirmed;
    }

    public void Ship()
    {
        if (Status != OrderStatus.Confirmed)
            throw new InvalidOperationException($"A {Status} order can't be shipped.");

        Status = OrderStatus.Shipped;
    }

    public void Deliver()
    {
        if (Status != OrderStatus.Shipped)
            throw new InvalidOperationException($"A {Status} order can't be delivered.");

        Status = OrderStatus.Delivered;
    }

    // The forgotten check: this works from every status, shipped and delivered included.
    public void Cancel() => Status = OrderStatus.Cancelled;
}
