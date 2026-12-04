using Microsoft.EntityFrameworkCore;

namespace Cqrs.Tests.Naive;

// The obvious way: reuse the write model for the read. It loads whole tracked products, every column
// (the wide Description included), and maps them in memory. The catalogue comes out right; the cost is hidden.
public sealed class NaiveGetCatalogue(CatalogueDbContext db)
{
    public async Task<IReadOnlyList<CatalogueItem>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var products = await db.Products.ToListAsync(cancellationToken);

        return products
            .OrderBy(p => p.Name)
            .Select(p => new CatalogueItem(p.Name, p.Price))
            .ToList();
    }
}
