using Microsoft.EntityFrameworkCore;

namespace Cqrs;

// The command side: load the tracked entity, let it change itself, and let the change tracker write the update.
public sealed class ChangeProductPrice(CatalogueDbContext db)
{
    public async Task HandleAsync(Guid productId, decimal newPrice, CancellationToken cancellationToken = default)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == productId, cancellationToken)
            ?? throw new InvalidOperationException($"Product {productId} was not found.");

        product.ChangePrice(newPrice);
        await db.SaveChangesAsync(cancellationToken);
    }
}
