using Microsoft.EntityFrameworkCore;

namespace Cqrs;

// One context and one database for both sides: simple CQRS splits the code paths, not the storage.
public sealed class CatalogueDbContext(DbContextOptions<CatalogueDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}
