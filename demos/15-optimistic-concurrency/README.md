# 15 · Optimistic concurrency

Shows two parallel `POST /stock-items/{id}/reservations` for the last keyboard. `StockItem.Version` maps to Postgres' `xmin`, so the second save matches no row and the client gets a 409 "The stock changed; try again" problem. The naive app has no version check: both reservations return 200, and one keyboard is sold twice.

Prerequisite: Docker Desktop (Linux containers) running. Run: `dotnet test --project demos/15-optimistic-concurrency/OptimisticConcurrency.Tests`

[Pattern note](../../docs/patterns/15-optimistic-concurrency.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](OptimisticConcurrency.Tests/ProofTests.cs)
