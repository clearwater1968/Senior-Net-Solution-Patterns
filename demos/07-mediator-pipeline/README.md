# 07 · Mediator + pipeline

Shows `PlaceOrder` and `CancelOrder` sent through a hand-rolled `Dispatcher`, with one logging step and one validation step registered once as open generics in `AddOrdering`. Both invalid requests are rejected and logged with no validation or logging code in either handler; the naive cancel handler, copied without its validation, lets an empty order ID through.

Run: `dotnet test --project demos/07-mediator-pipeline/MediatorPipeline.Tests`

[Pattern note](../../docs/patterns/07-mediator-pipeline.md) · [Guide row](../../PATTERN-GUIDE.md#request-flow--errors) · [Proof test](MediatorPipeline.Tests/ProofTests.cs)
