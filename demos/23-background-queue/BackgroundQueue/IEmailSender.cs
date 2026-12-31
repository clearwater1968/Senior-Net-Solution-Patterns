namespace BackgroundQueue;

// Sends the confirmation email of one order. The demo has no real sender, only the fake in the test project.
public interface IEmailSender
{
    Task SendAsync(Guid orderId, CancellationToken ct);
}
