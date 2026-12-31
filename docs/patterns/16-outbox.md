# 16 · Transactional outbox

**Category:** Integration and reliability · **Demo:** [`demos/16-outbox/`](../../demos/16-outbox/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
Save the event in an outbox table in the same transaction as the business change, and let a relay publish it to the broker afterwards, so a crash can delay an event but never lose it.

## The problem
Placing an order saves it to Postgres and then publishes `OrderPlaced` so Notifications and Inventory hear about it (#19). That is a **dual write**: two systems, no transaction spanning both. If the process dies after the commit and before the publish (a deploy, an out-of-memory kill, a broker blip), the order exists and the event never will. Nothing fails loudly: the customer simply gets no confirmation email and no stock is reserved. Publishing first is no better: a crash before the commit announces an order that doesn't exist. The database is the safe place to remember the event, because it already has the transaction the order is saved in.

## How it looks in .NET
- **One save, one transaction.** `PlaceOrder` adds the `Order` and an `OutboxMessage` row to `OrderingDbContext` and calls `SaveChangesAsync` once. EF Core applies all changes of one `SaveChanges` call in a transaction when the provider supports it ([Learn: Transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions)). That save is the `// PATTERN:` line in [`PlaceOrder.cs`](../../demos/16-outbox/Outbox/PlaceOrder.cs).
- **The outbox row.** `OutboxMessage(Id, Type, Payload, OccurredAt, ProcessedAt)`. `Id` is the event's `MessageId`, so every attempt publishes the same ID. `Payload` is the JSON, a `string` mapped to a `jsonb` column ([Npgsql: JSON mapping](https://www.npgsql.org/efcore/mapping/json.html)).
- **The relay.** `OutboxRelay.PublishPendingAsync` is one pass: read the rows with no `ProcessedAt` in `OccurredAt` order, publish each through `IMessagePublisher`, set `ProcessedAt` and save. Its `// PATTERN:` line marks the gap between publishing and marking.
- **In a real app** a `BackgroundService` runs the pass in a loop with a short delay, creating a scope (and a `DbContext`) per pass ([Learn: hosted services](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services)). `IMessagePublisher` is where `RabbitMQ.Client` plugs in: `BasicPublishAsync` to the fanout exchange as in [demo #19](../../demos/19-pub-sub/), with the message ID in the message properties ([.NET client API guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide)).

```csharp
var orderPlaced = new OrderPlaced(MessageId: Guid.NewGuid(), order.Id, total);
db.Orders.Add(order);
db.OutboxMessages.Add(new OutboxMessage(
    orderPlaced.MessageId, nameof(OrderPlaced), JsonSerializer.Serialize(orderPlaced), DateTimeOffset.UtcNow));
await db.SaveChangesAsync(ct); // the order and its event commit together, or not at all

// Later, in the relay:
foreach (var message in pending)
{
    await publisher.PublishAsync(message.Type, message.Payload, message.Id, ct);
    message.ProcessedAt = DateTimeOffset.UtcNow; // a crash before this save publishes the message again
    await db.SaveChangesAsync(ct);
}
```

## Trade-offs
- **At least once, never exactly once.** A crash between publishing and saving `ProcessedAt` publishes the event again on the next pass. Consumers must be idempotent, keyed on `MessageId` (pattern #17).
- **Latency.** Subscribers hear about the order one relay interval later, not at once.
- **One relay here.** Two relays running the same query would both publish every row. Concurrent relays claim rows with `SELECT … FOR UPDATE SKIP LOCKED`, so each row goes to one of them ([PostgreSQL: the locking clause](https://www.postgresql.org/docs/current/sql-select.html#SQL-FOR-UPDATE-SHARE)).
- **A table to look after.** Processed rows pile up and need a clean-up job. A failed publish stops the pass, so a row that can never be published blocks the rows behind it: a real relay needs a retry limit, a "failed" status and an alert, the same idea as a dead-letter queue ([#21](21-dead-letter-queue.md)).

## When NOT to use it
- The change and the side effect live in one database and one process: a domain event (#12) handled in the same transaction is enough.
- The event is a nice-to-have (a metrics ping) and losing one now and then is fine: publish directly.
- You don't want to hand-roll the relay: change data capture reads the outbox table from the database's log instead of polling it ([Debezium's outbox event router](https://debezium.io/documentation/reference/stable/transformations/outbox-event-router.html)), and MassTransit ships an EF Core outbox ([transactional outbox](https://masstransit.io/documentation/patterns/transactional-outbox)), but v9 is commercial ([v9 announcement](https://masstransit.io/introduction/v9-announcement)). Mentions only; this repo hand-rolls the pattern.

## Junior vs senior vs architect view
- **Junior:** saves, then publishes, and doesn't see the gap until an event goes missing in production. Grows out of [Layered architecture](00-prerequisites.md#layered-n-tier-architecture): a service method that calls the database and then the broker.
- **Senior:** spots every dual write, saves the event with the change, runs a relay, and makes every consumer idempotent (#17).
- **Architect:** picks polling relay vs CDC, owns delivery guarantees across services, and plans the outbox's clean-up and monitoring.

## Interview questions
1. **What is the dual-write problem?** Writing to the database and the broker with no shared transaction: a crash between the two leaves them disagreeing, and nothing retries.
2. **Why not publish inside the database transaction, before commit?** The broker isn't part of the transaction: the commit can still fail after the message is out, announcing an order that doesn't exist.
3. **Does the outbox give exactly-once delivery?** No. A crash after publishing and before marking the row sends it again: at least once, so consumers deduplicate on `MessageId`.
4. **How do you run more than one relay?** Claim rows with `FOR UPDATE SKIP LOCKED` inside a transaction, or partition rows between relays; otherwise they publish the same rows twice.
5. **Polling relay or CDC?** Polling is plain code and a query; CDC (Debezium) reads the write-ahead log with lower latency and no polling load, but adds infrastructure to run.

## Proof in this repo
`ProofTests.Without_outbox_a_crash_after_saving_loses_the_event` runs `NaivePlaceOrder` with a publisher that crashes on its first call: the order is in the Postgres Testcontainer, the broker received nothing, and the outbox table is empty, so no restart can recover the event. `ProofTests.With_outbox_the_event_is_delivered_after_restart` places the order through `PlaceOrder`, then the first relay pass crashes at the publish and the row stays unprocessed. After a "restart" (a new `OutboxRelay`, a new `OrderingDbContext` and a working publisher), the pass publishes exactly one `OrderPlaced` with the order's `MessageId`, and the row gets `ProcessedAt`.

## Learn more
- [microservices.io: Transactional outbox](https://microservices.io/patterns/data/transactional-outbox)
- [Learn: Transactions in EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [MS e-book: Integration events (designing atomicity and resiliency)](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/integration-event-based-microservice-communications)
