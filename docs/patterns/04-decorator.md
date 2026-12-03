# 04 · Decorator

**Category:** Composition and configuration · **Demo:** [`demos/04-decorator/`](../../demos/04-decorator/) · **Guide:** [Configuration & wiring](../../PATTERN-GUIDE.md#configuration--wiring)

## In one sentence
A class implements the same interface as a service and wraps it, adding behaviour such as caching or logging around each call, so neither the service nor its callers change.

## The problem
Every order line asks `IProductCatalogue.GetPrice(sku)`, and the catalogue behind it is slow (a database or a supplier's pricing API). The same few products are priced again and again, and every lookup goes all the way to the source. The obvious fix is to put a dictionary inside the catalogue. That works, but now one class does two jobs: pricing and caching are tested, changed and deployed together, every other catalogue needs its own copy of the cache, and there is no way to run the catalogue without it.

## How it looks in .NET
- `CachingProductCatalogue` implements `IProductCatalogue` and takes another `IProductCatalogue` in its constructor; a `ConcurrentDictionary` holds the prices.
- The container has no built-in "decorate": `AddCatalogue` registers the inner catalogue as its own type and `IProductCatalogue` as a factory that wraps it.
- In the demo: the `// PATTERN:` lines are the cache hit in `CachingProductCatalogue.GetPrice` and the wrapping registration in `CatalogueRegistration`. `AddCatalogue<TInner>()` takes the inner type, so the proof test wraps its counting catalogue through the same wiring.

```csharp
public class CachingProductCatalogue(IProductCatalogue inner) : IProductCatalogue
{
    private readonly ConcurrentDictionary<string, decimal> _pricesBySku = new();

    public decimal GetPrice(string sku) => _pricesBySku.GetOrAdd(sku, inner.GetPrice);
}

services.AddSingleton<TInner>();
services.AddSingleton<IProductCatalogue>(sp => new CachingProductCatalogue(sp.GetRequiredService<TInner>()));
```

## Trade-offs
- The lifetime matters: the cache lives in the decorator, so it must be a singleton (or at least outlive the lookups it serves). A transient decorator starts with an empty cache on every resolve and saves nothing.
- Hand-wired decoration is a factory per decorator. [Scrutor](https://github.com/khellang/Scrutor)'s `services.Decorate<IProductCatalogue, CachingProductCatalogue>()` replaces the existing registration with the wrapped one and keeps its lifetime, at the cost of a package and less visible wiring.
- Stacked decorators (caching around logging around retry) are hard to follow when debugging, and their order changes behaviour.
- `GetOrAdd` may call the inner catalogue more than once if two orders miss the same SKU at the same moment; it never caches a failed lookup.

## When NOT to use it
- The behaviour applies to every handler in the app (validation, logging of each request): a mediator pipeline (#7) or middleware does that once, instead of one decorator per interface.
- The cache needs expiry, invalidation or a shared store: that is cache-aside (#20) with `IMemoryCache` or `HybridCache`, not a dictionary that lives forever.
- Calls to an `HttpClient`: use a `DelegatingHandler` (added with `AddHttpMessageHandler`), which is the decorator pattern built into the HTTP pipeline.

## Junior vs senior vs architect view
- **Junior:** adds the dictionary inside the catalogue, or subclasses it to override `GetPrice`.
- **Senior:** keeps the catalogue as it is, wraps it in a decorator behind the same interface, and chooses the decorator's lifetime on purpose.
- **Architect:** decides which cross-cutting concerns are decorators per service and which belong in one pipeline, and keeps their order deliberate.

## Interview questions
1. **Decorator vs inheritance?** A subclass fixes the extra behaviour at compile time and multiplies with each combination; a decorator is composed at wiring time and can wrap any implementation of the interface.
2. **How do you register a decorator in Microsoft's container?** Register the inner service as its concrete type and the interface as a factory that wraps it, or use Scrutor's `Decorate`. The built-in container has no decorate method.
3. **Where does .NET use the pattern itself?** `DelegatingHandler` for `HttpClient`, and `Stream` wrappers such as `BufferedStream` and `GZipStream`.
4. **Decorator vs proxy vs adapter?** A decorator adds behaviour behind the same interface; a proxy controls access with the same interface; an adapter changes the interface (#5).

## Proof in this repo
`ProofTests.Without_decorator_repeated_lookups_hit_the_catalogue_every_time` registers `CountingProductCatalogue` directly as `IProductCatalogue` and prices one SKU three times: it is called 3 times. `ProofTests.With_decorator_repeated_lookups_call_the_inner_catalogue_once` uses `AddCatalogue<CountingProductCatalogue>()`, resolves `IProductCatalogue` for each of three lookups: the inner catalogue is called once and all three prices are equal. It also fails if the decorator is not a singleton.

## Learn more
- [Refactoring.Guru: Decorator](https://refactoring.guru/design-patterns/decorator)
- [Scrutor on GitHub](https://github.com/khellang/Scrutor)
- [MS Docs: DelegatingHandler outgoing request middleware](https://learn.microsoft.com/aspnet/core/fundamentals/http-requests#outgoing-request-middleware)
