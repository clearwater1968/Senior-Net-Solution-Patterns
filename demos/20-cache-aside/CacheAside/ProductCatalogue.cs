using Microsoft.Extensions.Caching.Hybrid;

namespace CacheAside;

// Cache-aside around the store: reads look in the cache first and fill it on a miss;
// writes go to the store and then remove the entry, so the next read loads the new data.
public class ProductCatalogue(HybridCache cache, ProductStore store)
{
    // PATTERN: the TTL is the staleness you accept. A change made behind the catalogue's back
    // (another service, a SQL script) shows up only when the entry expires, up to 5 minutes later.
    private static readonly HybridCacheEntryOptions FiveMinutes = new()
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromMinutes(5),
    };

    public ValueTask<Product> GetProduct(int id) =>
        cache.GetOrCreateAsync(Key(id), _ => ValueTask.FromResult(store.Get(id)), FiveMinutes);

    public async Task ChangePrice(int id, decimal price)
    {
        store.SetPrice(id, price);
        // PATTERN: remove after the write, not before: a read between the two would cache the old price again.
        await cache.RemoveAsync(Key(id));
    }

    private static string Key(int id) => $"product:{id}";
}
