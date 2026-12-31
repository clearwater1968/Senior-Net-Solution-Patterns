namespace BackgroundQueue;

public class PlaceOrder(EmailQueue queue)
{
    // Returns as soon as the email is queued. A real app would save the order first.
    public async Task<Guid> PlaceAsync(CancellationToken ct)
    {
        var orderId = Guid.NewGuid();
        await queue.EnqueueAsync(orderId, ct);
        return orderId;
    }
}
