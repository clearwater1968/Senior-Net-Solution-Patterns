# 14 · Specification

Shows one rule, "available to order" (`IsActive && StockOnHand > 0`), written once as `AvailableToOrderSpecification` and reused by the catalogue listing and the count for a category, so the two agree. The naive queries copy the rule, the count's copy forgets the stock check, and the page lists 2 products under a count of 3.

Run: `dotnet test --project demos/14-specification/SpecificationPattern.Tests`

[Pattern note](../../docs/patterns/14-specification.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](SpecificationPattern.Tests/ProofTests.cs)
