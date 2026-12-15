namespace PubSub.Tests.Naive;

// Notifications as a class that Ordering calls directly. It records what it was asked to send.
public class NaiveNotificationSender
{
    private readonly List<Guid> _confirmationsSent = [];

    public IReadOnlyList<Guid> ConfirmationsSent => _confirmationsSent;

    public Task SendOrderConfirmationAsync(Guid orderId, CancellationToken ct)
    {
        _confirmationsSent.Add(orderId);
        return Task.CompletedTask;
    }
}
