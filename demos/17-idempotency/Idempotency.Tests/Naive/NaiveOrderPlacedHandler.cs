namespace Idempotency.Tests.Naive;

// The same handler written the obvious way: every OrderPlaced that arrives becomes a notification.
// A broker delivers at least once, so a redelivered message becomes a second email.
public sealed class NaiveOrderPlacedHandler(IdempotencyDbContext db)
{
    public async Task HandleAsync(OrderPlaced message, CancellationToken cancellationToken)
    {
        db.Notifications.Add(new Notification(Guid.NewGuid(), message.OrderId, $"Thank you for your order of {message.Total:0.00}."));
        await db.SaveChangesAsync(cancellationToken);
    }
}
