# 09 · Vertical slices

Shows a Minimal API split into `PlaceOrder` and `CancelOrder` feature slices, each with its own endpoint, request and handler. The rule: a slice references no other slice, public types included; shared code lives in `VerticalSlices.Orders`. An architecture test enforces it, and is seen failing on naive slices that break it.

Run: `dotnet test --project demos/09-vertical-slices/VerticalSlices.Tests`

[Pattern note](../../docs/patterns/09-vertical-slices.md) · [Guide row](../../PATTERN-GUIDE.md#request-flow--errors) · [Proof test](VerticalSlices.Tests/ProofTests.cs)
