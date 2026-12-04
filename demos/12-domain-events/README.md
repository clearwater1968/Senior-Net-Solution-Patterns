# 12 · Domain events

Shows an `Order` that raises `OrderPlaced` when it is placed, and a handler that reserves Inventory stock inside the same `SaveChangesAsync`, so the order and its reservation are saved together or not at all. The naive version saves the order first and reserves stock in a second save, so a failed reservation leaves an order with no stock behind it. EF Core on SQLite in-memory, no container.

Run: `dotnet test --project demos/12-domain-events/DomainEvents.Tests`

[Pattern note](../../docs/patterns/12-domain-events.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](DomainEvents.Tests/ProofTests.cs)
