# 20 · Cache-aside

**Category:** Integration and reliability · **Demo:** [`demos/20-cache-aside/`](../../demos/20-cache-aside/) · **Guide:** [Performance](../../PATTERN-GUIDE.md#performance)

## In one sentence
The code reads from a cache first and, on a miss, loads from the database and stores the result, and every write removes the cached entry, so slow-changing data such as the catalogue is read from the database once instead of on every request.

## The problem
Every product page asks the database for the same product: name, price, description. Prices change a few times a week, but the catalogue is read thousands of times an hour, so almost every query returns what the last one did. Adding a cache fixes the load and creates a new problem: after a price change, the cache keeps serving the old price. Nothing fails; customers just see 49.99 at checkout for a product that now costs 39.99.

## How it looks in .NET
- [`HybridCache`](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid) (.NET 9+, package `Microsoft.Extensions.Caching.Hybrid`), registered with `services.AddHybridCache()`. `GetOrCreateAsync(key, factory, options)` is cache-aside in one call: it returns the cached value, or runs the factory on a miss and stores its result.
- `HybridCacheEntryOptions.Expiration` sets the TTL; `LocalCacheExpiration` sets it for the in-memory level. `RemoveAsync(key)` drops an entry.
- In the demo: `ProductCatalogue` in [`demos/20-cache-aside/CacheAside/`](../../demos/20-cache-aside/CacheAside/). The `// PATTERN:` lines are the 5-minute entry options and the `RemoveAsync` after the store write in `ChangePrice`.

```csharp
public ValueTask<Product> GetProduct(int id) =>
    cache.GetOrCreateAsync($"product:{id}", _ => ValueTask.FromResult(store.Get(id)), FiveMinutes);

public async Task ChangePrice(int id, decimal price)
{
    store.SetPrice(id, price);
    await cache.RemoveAsync($"product:{id}"); // after the write, so no read can re-cache the old price
}
```

## Trade-offs
- **The TTL is the staleness you accept.** Removal only covers writes that go through `ChangePrice`; a price changed by another service or a SQL script shows up only when the entry expires. Choose the TTL from "how long may a customer see the old price", not from performance.
- **Invalidation is the real decision.** Every write path must know every key it affects. One product key is easy; a cached category list that holds that product is not. `HybridCache` adds tags for that: create entries with `tags: ["category:keyboards"]` and call `RemoveByTagAsync("category:keyboards")` ([Learn: HybridCache](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid)).
- **Stampede protection is built in.** When many requests miss the same key at once, `HybridCache` runs the factory for one of them and the others wait for its result ([Learn](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid)). That holds within one `HybridCache` instance only: ten servers can still run the factory ten times.
- **Each server has its own memory.** Removing an entry on one server leaves it on the others until it expires. A distributed second level (Redis, through an `IDistributedCache` registration that `HybridCache` picks up) shares entries, at the cost of running Redis ([Learn](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid)). Even then, each server keeps its own in-memory copy until `LocalCacheExpiration`, so keep that short. This repo is in-memory only (brief section 6).

## When NOT to use it
- Data that must never be stale: stock levels for a reservation, an order's payment status. Read those from the database (#15 for conflicts).
- Data read rarely, or by key combinations that almost never repeat: every read is a miss, and the cache only adds memory and code.
- A slow query that is slow because of a missing index or a select of every column: fix the query first (#6), then cache what is still slow.

## Junior vs senior vs architect view
- **Junior:** puts a `static Dictionary` in front of the database (or a decorator around it, #4) that never expires and is never cleared.
- **Senior:** uses `HybridCache` with explicit expiry, removes entries on every write path, and states the staleness the business accepts.
- **Architect:** decides which data is cached at which level (in memory, Redis, CDN), and how invalidation reaches every server, for example through integration events.

## Interview questions
1. **What is cache-aside?** The application owns the cache: read the cache, on a miss load from the database and put it in the cache; on a write update the database and remove the entry. The database stays the source of truth.
2. **Remove or update the entry on a write?** Remove. Updating risks two concurrent writers leaving the older value in the cache; after a removal the next read loads whatever the database holds.
3. **What is a cache stampede and how does `HybridCache` help?** Many requests miss a popular key at once (after a restart or an expiry) and all query the database. `HybridCache` lets one caller per key run the factory and gives its result to the others, per instance.
4. **How do you pick a TTL?** From the staleness the business accepts for data changed outside the code that removes entries, then check the hit rate. Removal on write handles the rest.
5. **`IMemoryCache`, `IDistributedCache` or `HybridCache`?** `HybridCache` in new code: one API over an in-memory and an optional distributed level, with stampede protection and serialization handled for you.

## Proof in this repo
`ProofTests.Without_cache_aside_repeated_reads_hit_the_store_every_time` reads one product three times through `NaiveCatalogue`: `ProductStore.Reads` is 3. `ProofTests.With_cache_aside_repeated_reads_hit_the_store_once` makes three `GetProduct` calls through `ProductCatalogue`: `Reads` is 1 and all three products are equal. `ProofTests.ChangePrice_removes_the_cached_entry_so_the_next_read_sees_the_new_price` reads, changes the price and reads again: the second read returns 39.99 and `Reads` is 2. It fails if the `RemoveAsync` line is removed.

## Learn more
- [Azure Architecture Center: Cache-Aside pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside)
- [MS Docs: HybridCache library in ASP.NET Core](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid)
