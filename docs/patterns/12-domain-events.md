# 12 · Domain events

**Category:** Domain and data · **Demo:** [`demos/12-domain-events/`](../../demos/12-domain-events/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
An aggregate records that something happened (`OrderPlaced`), and in-process handlers react to it inside the same unit of work, so a side effect in another aggregate (reserving stock) is saved together with the change that caused it, or not at all.

## The problem
Placing an order has to reserve Inventory stock. Written the obvious way, the service saves the order, then loads the `StockItem`, reserves 3 keyboards and saves again. With only 2 in stock, `Reserve` throws before the second save runs, but the first save has already happened: the database holds an order nobody can ship, and stock still says 2. Nothing undoes the first save. The same service also grows a line for every new side effect of placing an order (stock, loyalty points, a confirmation email), and it must know all of them.

## How it looks in .NET
- **Events:** `IDomainEvent` is a marker; `OrderPlaced(OrderId, Lines)` is a past-tense record. `Order.Place()` only adds it to a private list, exposed as `DomainEvents`, with `ClearDomainEvents()`. The order doesn't know who listens. `Order` and `Quantity` are copied from `demos/11-aggregate-value-objects`.
- **Handlers:** `IDomainEventHandler<TEvent>`; `ReserveStockOnOrderPlaced` loads the `StockItem` from the same `OrderingDbContext` and calls `Reserve`, which throws `OutOfStockException` rather than go below zero. It never saves.
- **Dispatcher:** `DomainEventDispatcher`, hand-rolled, resolves every `IDomainEventHandler<OrderPlaced>` from Microsoft DI. It is scoped, so its handlers get the `DbContext` of the same scope ([#1](01-dependency-injection.md)).
- **`OrderingDbContext.SaveChangesAsync`** collects the events from tracked orders, clears them, dispatches them, and only then calls the base save. That ordering is the `// PATTERN:` line.

```csharp
public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
{
    var orders = ChangeTracker.Entries<Order>().Select(entry => entry.Entity).ToList();
    var domainEvents = orders.SelectMany(order => order.DomainEvents).ToList();
    orders.ForEach(order => order.ClearDomainEvents());

    // Before the base save: the handlers' changes join this save, and a throwing handler stops it.
    foreach (var domainEvent in domainEvents)
        await dispatcher.Dispatch(domainEvent, ct);

    return await base.SaveChangesAsync(ct);
}
```

## Trade-offs
- **Before or after `SaveChanges`.** Before (this demo): the handlers' changes are part of the one `SaveChanges`, which EF Core applies in one transaction by default ([Learn: Transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions#default-transaction-behavior)), so order and stock succeed or fail together. After: the order is committed first and the handlers run in a second transaction, so a failing handler leaves the half-saved state the naive version shows, and you need eventual consistency and compensation ([MS e-book](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation#single-transaction-across-aggregates-versus-eventual-consistency-across-aggregates)). Before is the simple choice when both aggregates live in one database.
- **Indirection.** "Go to definition" on `Place()` doesn't show that stock gets reserved; you find the handlers by their event type. More handlers per event means the order they run in matters, and one failing handler fails them all.
- **Bigger transactions.** One save that touches two aggregates holds locks on both. Many DDD authors prefer one aggregate per transaction and eventual consistency for the rest (e-book, same section).
- **Where to dispatch.** This demo overrides only `SaveChangesAsync(CancellationToken)`, the one save it uses. A real app covers every save overload, or dispatches from a `SaveChangesInterceptor` ([Learn](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors#savechanges-interception)).
- **With MediatR**, events implement `INotification`, handlers implement `INotificationHandler<T>`, and the `DbContext` publishes each event before the base save: the same shape as here, with the dispatcher from a library (as in the e-book's eShop sample). Mention only: this repo hand-rolls it.

## When NOT to use it
- The side effect belongs to another service or must happen only after the commit (an email, a message to Notifications): that is an **integration event** (#19), written through an outbox (#16) so it is never sent for a rolled-back order.
- One aggregate, one obvious follow-up step that never grows: making both changes in one method before one `SaveChanges` is clearer than an event and a handler class.

## Junior vs senior vs architect view
- **Junior:** calls every side effect from the service, one save after another. Grows out of [Observer (.NET events)](00-prerequisites.md#observer-net-events).
- **Senior:** lets the aggregate record the event, dispatches it inside `SaveChanges` so the side effects share the unit of work, and knows what dispatching after the save would cost.
- **Architect:** keeps domain events inside one module and one database; anything that crosses a boundary becomes an integration event with an outbox and idempotent consumers (#16, #17, #19).

## Interview questions
1. **Domain event or integration event?** A domain event is in-process, inside one domain and usually one transaction. An integration event tells other services about a committed change, goes through a broker, and is asynchronous.
2. **Dispatch before or after `SaveChanges`?** Before: one transaction, all or nothing. After: the trigger commits on its own, and a failed handler leaves the aggregates inconsistent unless you compensate.
3. **Why does the aggregate record events instead of calling handlers?** The model stays free of infrastructure, events are dispatched at a known point (the save), and a test can read `DomainEvents` without a database.
4. **Why clear the events before dispatching?** So a handler that saves again, or a retried save, doesn't dispatch the same event twice.

## Proof in this repo
`ProofTests.Without_domain_events_an_order_is_saved_without_its_stock` runs `NaivePlaceOrder` on an order for 3 keyboards with 2 in stock: the order's save succeeds, then `stock.Reserve` throws `OutOfStockException` before the second save runs, and a fresh `OrderingDbContext` finds the order saved and stock still at 2. `ProofTests.With_domain_events_order_and_stock_are_saved_together` places the same order through `Order.Place()`: `SaveChangesAsync` throws `OutOfStockException` from the handler, and a fresh context finds no order and stock still at 2. Both run on one open SQLite in-memory connection, because that database lives only while its connection is open ([Learn: SQLite in-memory](https://learn.microsoft.com/en-us/ef/core/testing/testing-without-the-database#sqlite-in-memory)).

## Learn more
- [MS e-book: Domain events](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation)
- [Learn: Transactions (EF Core)](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [Learn: SQLite in-memory for tests](https://learn.microsoft.com/en-us/ef/core/testing/testing-without-the-database#sqlite-in-memory)
