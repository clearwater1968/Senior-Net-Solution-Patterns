# 02 · Options

Shows a missing `Shipping:FreeShippingThreshold`. Bound and validated without `ValidateOnStart`, the app starts and the first `ShippingCalculator.Quote` throws; with `ValidateOnStart` in `AddShipping`, startup itself fails.

Run: `dotnet test --project demos/02-options/OptionsPattern.Tests`

[Pattern note](../../docs/patterns/02-options.md) · [Guide row](../../PATTERN-GUIDE.md#configuration--wiring) · [Proof test](OptionsPattern.Tests/ProofTests.cs)
