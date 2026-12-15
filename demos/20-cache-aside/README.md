# 20 · Cache-aside

Shows one product read three times. The naive catalogue reads the store every time; `ProductCatalogue` reads through `HybridCache`, so the store is read once, and `ChangePrice` removes the cached entry so the next read sees the new price.

Run: `dotnet test --project demos/20-cache-aside/CacheAside.Tests`

[Pattern note](../../docs/patterns/20-cache-aside.md) · [Guide row](../../PATTERN-GUIDE.md#performance) · [Proof test](CacheAside.Tests/ProofTests.cs)
