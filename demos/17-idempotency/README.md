# 17 · Idempotency

Shows two proof pairs. Notifications' `OrderPlacedHandler` gets the same `OrderPlaced` twice and writes one notification, because the message ID's primary key refuses the second copy; the naive handler writes two. A client retries `POST /payments` with the same `Idempotency-Key` and is charged once, with the stored response replayed; the naive API charges twice. A repeat while the first is still charging gets 409.

Prerequisite: Docker Desktop (Linux containers) running. Run: `dotnet test --project demos/17-idempotency/Idempotency.Tests`

[Pattern note](../../docs/patterns/17-idempotency.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](Idempotency.Tests/ProofTests.cs)
