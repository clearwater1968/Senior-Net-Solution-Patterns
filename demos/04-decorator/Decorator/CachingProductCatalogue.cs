using System.Collections.Concurrent;

namespace Decorator;

// Adds caching around any IProductCatalogue. Callers still ask for IProductCatalogue and cannot
// tell the difference; the catalogue it wraps stays exactly as it was.
// Prices are kept for the decorator's lifetime: expiry and invalidation belong to cache-aside, not here.
public class CachingProductCatalogue(IProductCatalogue inner) : IProductCatalogue
{
    // Concurrent: one decorator instance may serve orders placed in parallel, which read and fill the cache at once.
    private readonly ConcurrentDictionary<string, decimal> _pricesBySku = new();

    // PATTERN: a hit returns the stored price; only a miss calls the wrapped catalogue, so the slow source is asked once per product.
    public decimal GetPrice(string sku) => _pricesBySku.GetOrAdd(sku, inner.GetPrice);
}
