using Microsoft.EntityFrameworkCore;

namespace Cqrs;

// The read side's own shape: only what the catalogue list shows.
public sealed record CatalogueItem(string Name, decimal Price);

// The query side: no entity, no change tracking, no domain rules. It reads the same table the command writes.
public sealed class GetCatalogue(CatalogueDbContext db)
{
    public async Task<IReadOnlyList<CatalogueItem>> HandleAsync(CancellationToken cancellationToken = default) =>
        await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            // PATTERN: project in the query, so EF Core selects only Name and Price and has no entities to track.
            .Select(p => new CatalogueItem(p.Name, p.Price))
            .ToListAsync(cancellationToken);
}
