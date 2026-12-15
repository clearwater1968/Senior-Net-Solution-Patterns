# 16 · Transactional outbox

Shows `PlaceOrder` saving an order and its `OrderPlaced` event in one transaction, and `OutboxRelay` publishing the event after a simulated crash and restart. The naive version saves the order, then publishes: a crash in between leaves the order saved and the event lost for good.

Prerequisite: Docker Desktop (Linux containers) running. Run: `dotnet test --project demos/16-outbox/Outbox.Tests`

[Pattern note](../../docs/patterns/16-outbox.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](Outbox.Tests/ProofTests.cs)
