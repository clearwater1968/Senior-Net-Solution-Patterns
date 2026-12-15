# 17 · Idempotency (idempotent consumer, idempotency keys)

**Category:** Integration and reliability · **Demo:** [`demos/17-idempotency/`](../../demos/17-idempotency/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
Make doing the same thing twice give the same result as doing it once: a consumer records each message ID it has handled, and an endpoint stores the response for each `Idempotency-Key`, so a redelivered message or a retried request changes nothing.

## The problem
A broker, like the one behind pub/sub (#19), delivers **at least once**: a consumer that crashes before its ack gets the message again ([RabbitMQ: Reliability](https://www.rabbitmq.com/docs/reliability)), and an outbox (#16) re-publishes anything it isn't sure went out. So Notifications will see the same `OrderPlaced` twice, and the customer gets two emails. On the HTTP side, a client whose `POST /payments` timed out can't know whether the charge happened. Retrying is the right move (#18), but a naive endpoint charges the customer a second time.

## How it looks in .NET
- **Idempotent consumer:** `OrderPlacedHandler` adds a `ProcessedMessage(MessageId, ProcessedAt)` and the `Notification` and calls `SaveChangesAsync` once. That save is one transaction ([Learn: Transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions)), so on a duplicate both inserts roll back. The duplicate key surfaces as `DbUpdateException` wrapping a `PostgresException` with SQLSTATE `23505` ([Postgres error codes](https://www.postgresql.org/docs/current/errcodes-appendix.html)), which the handler treats as "already handled".
- **The primary key is the referee, not a pre-check.** "Have I seen this ID?" then "insert" leaves a gap: two copies handled at once both see "no" and both send. A unique index has no gap: Postgres makes the second insert wait for the first transaction and fails it if that commits ([Postgres: unique checks](https://www.postgresql.org/docs/current/index-unique-checks.html)).
- **Idempotency keys:** the client sends one `Idempotency-Key` per payment and the same key on every retry ([IETF draft](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/), [Stripe](https://docs.stripe.com/api/idempotent_requests)). `POST /payments` inserts an `IdempotencyRecord` with no response to **claim** the key, charges through `IPaymentGateway`, then stores the status and body on the record. A repeat that finds a stored response gets those exact bytes back; one that finds the claim still empty gets `409`. The header is a required `[FromHeader]` parameter, so a request without it is the framework's own `400` ([Learn: parameter binding](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/parameter-binding#optional-parameters)).
- **Code:** [`OrderPlacedHandler.cs`](../../demos/17-idempotency/Idempotency/OrderPlacedHandler.cs) and [`Program.cs`](../../demos/17-idempotency/Idempotency/Program.cs); the `// PATTERN:` lines are the two inserts. Postgres via Testcontainers, `EnsureCreated`, no migrations; no broker, the redelivery is simulated.

```csharp
db.IdempotencyRecords.Add(new IdempotencyRecord(key, DateTimeOffset.UtcNow));
try
{
    await db.SaveChangesAsync(ct); // claims the key; only one request can
}
catch (DbUpdateException duplicate) when (duplicate.IsUniqueViolation())
{
    var existing = await db.IdempotencyRecords.AsNoTracking().SingleAsync(r => r.Key == key, ct);
    return existing.StatusCode is int status
        ? Results.Text(existing.ResponseBody, "application/json", statusCode: status) // replay
        : Results.Problem(statusCode: 409, title: "A request with this key is in progress");
}
await gateway.ChargeAsync(request.OrderId, request.Amount, request.Currency, ct);
```

## Trade-offs
- A table that grows with every message and key; a real system expires rows after a **TTL** longer than any client's retry window, and a key reused after expiry charges again.
- **Same key, different body:** a client bug, not a retry. Store a hash of the request with the key and answer `422` when it differs (Stripe does). This demo doesn't.
- **A failed charge leaves the key claimed**, so every retry gets `409` forever. Fix: delete the claim when the charge fails, or store the failure as the response so retries replay it. The demo leaves it, so the gap stays visible.
- The dedupe and the work must share one transaction. If the side effect is outside the database (an email API), record the ID first and accept at-most-once, or make that call idempotent too.

## When NOT to use it
- Operations that are naturally idempotent: `PUT` of a whole resource, "set status to Shipped", an upsert by natural key.
- Reads (`GET`), and fire-and-forget telemetry where a duplicate costs nothing.

## Junior vs senior vs architect view
- **Junior:** assumes each message arrives once and each click sends one request.
- **Senior:** assumes duplicates, lets a unique key decide, replays stored responses, and designs the in-progress and failure cases.
- **Architect:** makes at-least-once plus idempotent handlers the system's contract: outbox (#16) out, idempotent consumers in, keys on every money-moving API, with retention rules for the dedupe tables.

## Interview questions
1. **Why must a consumer be idempotent?** Brokers and outboxes deliver at least once; exactly-once delivery isn't on offer, so exactly-once *effect* is built in the consumer.
2. **Why not check "processed?" before handling?** Check-then-act races: two copies both pass the check. The primary key insert in the same transaction as the work is atomic.
3. **What does the server store for an idempotency key?** The key, the response's status and body (and ideally a request hash), so a retry gets the same answer, payment ID included.
4. **A retry arrives while the first request is still running?** It finds the claim with no response and gets `409`; the client retries later and then gets the stored response.
5. **What if the charge fails?** The claim must not block retries forever: release it, or store the failure as the response.

## Proof in this repo
- `Without_idempotency_a_redelivered_message_creates_two_notifications` / `With_idempotency_a_redelivered_message_creates_one_notification`: the handler runs twice with the same `OrderPlaced`; the naive one writes two notifications, the real one one.
- `Without_idempotency_key_a_retried_payment_is_charged_twice` / `With_idempotency_key_a_retried_payment_is_charged_once_and_gets_the_same_response`: the same POST and key twice; a counting gateway sees two charges from `NaivePaymentsApi`, one from `Program.cs`, which returns the same 201 and body both times.
- `With_idempotency_key_a_repeat_while_the_first_is_charging_gets_409`: a gateway holds the first charge open on a `TaskCompletionSource`; the repeat gets `409`, then the first completes. One charge.

## Learn more
- [microservices.io: Idempotent consumer](https://microservices.io/patterns/communication-style/idempotent-consumer.html)
- [IETF: The Idempotency-Key HTTP header field](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/)
- [Stripe: Idempotent requests](https://docs.stripe.com/api/idempotent_requests)
