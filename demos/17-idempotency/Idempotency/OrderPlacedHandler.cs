using Microsoft.EntityFrameworkCore;

namespace Idempotency;

// Notifications' consumer of OrderPlaced. A broker delivers at least once, so the same message can arrive twice.
// The caller gives each delivery its own DbContext (a scope per message), as a real consumer host does.
public sealed class OrderPlacedHandler(IdempotencyDbContext db)
{
    public async Task HandleAsync(OrderPlaced message, CancellationToken cancellationToken)
    {
        // PATTERN: record the message ID in the same save as the notification, with no "seen it?" query first.
        // The primary key is the referee: a second copy, even one arriving at the same moment, fails to insert.
        db.ProcessedMessages.Add(new ProcessedMessage(message.MessageId, DateTimeOffset.UtcNow));
        db.Notifications.Add(new Notification(Guid.NewGuid(), message.OrderId, $"Thank you for your order of {message.Total:0.00}."));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException duplicate) when (duplicate.IsUniqueViolation())
        {
            // Already handled: the save was one transaction, so no second notification was written either.
            // Returning normally lets the consumer ack the redelivery.
        }
    }
}
