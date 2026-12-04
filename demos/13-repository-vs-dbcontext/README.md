# 13 · Repository vs DbContext

Shows "confirm an order" written twice against Postgres: through `IOrderRepository` and `IUnitOfWork`, and straight on `OrderingDbContext`. Both save the same state; a test whose query forgets `Include(o => o.Lines)` shows `Confirm()` rejecting an order that has lines, the mistake the repository's one loading place rules out.

Prerequisite: Docker Desktop (Linux containers) running. Run: `dotnet test --project demos/13-repository-vs-dbcontext/RepositoryVsDbContext.Tests`

[Pattern note](../../docs/patterns/13-repository-vs-dbcontext.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](RepositoryVsDbContext.Tests/ProofTests.cs)
