# 11 · Aggregate & value objects

Shows an `Order` aggregate root with `Quantity` and `Money` value objects: a line for −1 or 0 keyboards can't be created, and a confirmed order refuses new lines with a `DomainException`, which `OrderService` turns into a Conflict `Result`. The naive order, with public setters and a raw `int`, accepts both. No database.

Run: `dotnet test --project demos/11-aggregate-value-objects/AggregateValueObjects.Tests`

[Pattern note](../../docs/patterns/11-aggregate-value-objects.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](AggregateValueObjects.Tests/ProofTests.cs)
