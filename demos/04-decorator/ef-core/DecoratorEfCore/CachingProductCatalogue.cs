using Microsoft.Extensions.Caching.Memory;

namespace DecoratorEfCore;

// Adds caching around any IProductCatalogue. Unlike the in-memory example, the prices live in the
// injected IMemoryCache and not in this class, so the decorator itself can be created anew for every scope.
public class CachingProductCatalogue(IProductCatalogue inner, IMemoryCache cache) : IProductCatalogue
{
    // PATTERN: a hit returns the cached price; only a miss calls the wrapped catalogue, so the database is asked once per product until the entry expires.
    public Task<decimal> GetPrice(string sku, CancellationToken ct = default) =>
        cache.GetOrCreateAsync($"catalogue:price:{sku}", entry =>
        {
            // The cache outlives every request, so without an expiry a price changed in the database
            // would stay unseen until the app restarts. Removing an entry on a change is cache-aside (#20).
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return inner.GetPrice(sku, ct);
        });
}
