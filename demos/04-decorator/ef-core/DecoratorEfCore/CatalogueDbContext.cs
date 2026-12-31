// Copied from demos/06-cqrs, plus the key: EF Core does not recognise Sku as one by its name.
using Microsoft.EntityFrameworkCore;

namespace DecoratorEfCore;

public sealed class CatalogueDbContext(DbContextOptions<CatalogueDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Product>().HasKey(p => p.Sku);
}
