namespace StateMachine;

public sealed class Order
{
    public OrderStatus Status { get; private set; } = OrderStatus.Placed;

    // The only way to change the status, so no caller can skip the table. A refused action throws
    // before the assignment, which leaves the order as it was.
    public void Apply(OrderAction action) => Status = OrderLifecycle.Next(Status, action);
}
