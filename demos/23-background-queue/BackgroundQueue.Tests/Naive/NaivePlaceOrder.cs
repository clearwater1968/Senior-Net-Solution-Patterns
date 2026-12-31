namespace BackgroundQueue.Tests.Naive;

public class NaivePlaceOrder(IEmailSender sender)
{
    // The caller doesn't wait for the email, which is the point. But nothing else waits for it either:
    // the host has never heard of this task.
    public Guid Place()
    {
        var orderId = Guid.NewGuid();
        _ = Task.Run(() => sender.SendAsync(orderId, CancellationToken.None));
        return orderId;
    }
}
