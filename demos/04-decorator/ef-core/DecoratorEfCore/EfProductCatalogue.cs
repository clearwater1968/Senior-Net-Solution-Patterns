using Microsoft.EntityFrameworkCore;

namespace DecoratorEfCore;

// The real catalogue: every call is a database query. It knows nothing about caching.
public class EfProductCatalogue(CatalogueDbContext db) : IProductCatalogue
{
    // Selects only the price, so no Product entity is loaded or tracked. An unknown SKU throws.
    public Task<decimal> GetPrice(string sku, CancellationToken ct = default) =>
        db.Products.Where(p => p.Sku == sku).Select(p => p.Price).SingleAsync(ct);
}
