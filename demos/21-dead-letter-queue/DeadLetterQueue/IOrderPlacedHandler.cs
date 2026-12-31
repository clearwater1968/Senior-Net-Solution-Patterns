namespace DeadLetterQueue;

// What Notifications does with an OrderPlaced, such as emailing the customer. It throws when it can't.
// The demo has no real handler, only the fake in the test project.
public interface IOrderPlacedHandler
{
    Task HandleAsync(OrderPlaced message, CancellationToken ct);
}
