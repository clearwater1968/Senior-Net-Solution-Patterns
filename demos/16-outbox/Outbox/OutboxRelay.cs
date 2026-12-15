using Microsoft.EntityFrameworkCore;

namespace Outbox;

// One pass over the outbox. A real app runs it in a loop in a BackgroundService; the tests call it directly.
// Built for a single relay: two relays at once would both read the same rows (see the pattern note).
public sealed class OutboxRelay(OrderingDbContext db, IMessagePublisher publisher)
{
    public async Task PublishPendingAsync(CancellationToken ct)
    {
        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.OccurredAt)
            .ToListAsync(ct);

        foreach (var message in pending)
        {
            await publisher.PublishAsync(message.Type, message.Payload, message.Id, ct);

            // PATTERN: published first, marked second. A crash between the two publishes this message again on the
            // next pass: delivery is at least once, so consumers must be idempotent (pattern #17).
            message.ProcessedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct); // per message, so a crash later in the pass doesn't resend the ones already done
        }
    }
}
