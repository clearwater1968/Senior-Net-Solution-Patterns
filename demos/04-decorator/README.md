# 04 · Decorator

Shows the same product priced three times. Registered directly, the catalogue is asked every time; with `CachingProductCatalogue` wrapped around it in `AddCatalogue`, it is asked once, and neither the catalogue nor its callers change.

Run: `dotnet test --project demos/04-decorator/Decorator.Tests`

[Pattern note](../../docs/patterns/04-decorator.md) · [Guide row](../../PATTERN-GUIDE.md#configuration--wiring) · [Proof test](Decorator.Tests/ProofTests.cs)
