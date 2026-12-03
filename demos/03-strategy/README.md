# 03 · Strategy

Shows a new `"Wholesale"` customer type. The naive `switch` silently charges full price; with one `IDiscountStrategy` per type and `PriceCalculator` picking by type, Wholesale is added by registering one class, with no change to existing code.

Run: `dotnet test --project demos/03-strategy/Strategy.Tests`

[Pattern note](../../docs/patterns/03-strategy.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](Strategy.Tests/ProofTests.cs)
