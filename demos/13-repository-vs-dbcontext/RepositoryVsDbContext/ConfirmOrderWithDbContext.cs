using Microsoft.EntityFrameworkCore;

namespace RepositoryVsDbContext;

// The DbContext version: no extra interfaces, the handler queries EF Core directly.
// Fewer lines, but every handler that loads an order writes its own query and must remember the lines.
public sealed class ConfirmOrderWithDbContext(OrderingDbContext db)
{
    public async Task HandleAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {orderId} was not found.");

        order.Confirm();
        await db.SaveChangesAsync(cancellationToken);
    }
}
