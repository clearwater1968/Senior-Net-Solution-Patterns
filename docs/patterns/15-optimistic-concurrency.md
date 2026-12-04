# 15 · Optimistic concurrency

**Category:** Domain and data · **Demo:** [`demos/15-optimistic-concurrency/`](../../demos/15-optimistic-concurrency/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
Let writers work without locks, but make every save check that the row still has the version it was read with, so the second of two racing writers gets a conflict instead of silently overwriting the first.

## The problem
One keyboard is left in stock. Two customers reserve it at the same moment: both requests load `Available = 1`, both reserve, and both save `Available = 0`. The second `UPDATE` matches on the `Id` alone, so it overwrites the first: both customers get 200, the database says 0, and nothing looks wrong. This **lost update** is a stock oversell that shows up only as an angry customer. It is rare, which is why it ships: without a test barrier the race oversold about 1 run in 50.

## How it looks in .NET
- **The token:** `StockItem.Version` is a `uint` with `[Timestamp]`. Npgsql maps it to Postgres' `xmin` system column, which changes on every update, so the table gets no extra column. `[Timestamp]` marks a database-generated concurrency token ([Learn: Handling Concurrency Conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency#native-database-generated-concurrency-tokens)); the `xmin` mapping is Npgsql's ([Npgsql: Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html)).
- **The check:** EF Core adds the original token to the update, `UPDATE "StockItems" SET "Available" = @p0 WHERE "Id" = @p1 AND xmin = @p2`. If it matches 0 rows, `SaveChangesAsync` throws `DbUpdateConcurrencyException` ([Learn: Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)).
- **Why the second writer matches 0 rows:** `SaveChanges` runs in a transaction ([Learn](https://learn.microsoft.com/en-us/ef/core/saving/transactions)). Under Postgres' default READ COMMITTED, the second `UPDATE` waits on the first one's row lock, then re-checks its `WHERE` against the committed row, whose `xmin` has moved ([Postgres: Read Committed](https://www.postgresql.org/docs/current/transaction-iso.html#XACT-READ-COMMITTED)). The proof test shows the outcome (one 200, one 409), not the lock wait itself.
- **The edge:** `Program.cs` catches the exception and returns a 409 problem, "The stock changed; try again". The `// PATTERN:` lines are this catch and the `[Timestamp]` on `StockItem.Version`. An empty shelf is a separate 409, "Out of stock".
- **Old posts:** `UseXminAsConcurrencyToken()` was obsoleted in Npgsql EF 7 ([release notes](https://www.npgsql.org/efcore/release-notes/7.0.html)). No release note announces its removal, but it is gone from the provider's source from [v9.0.0](https://github.com/npgsql/efcore.pg/blob/v9.0.0/src/EFCore.PG/Extensions/BuilderExtensions/NpgsqlEntityTypeBuilderExtensions.cs) on, and against this demo's Npgsql 11 a call fails to build (CS1061). Use `[Timestamp]` or `IsRowVersion()` ([Learn](https://learn.microsoft.com/en-us/ef/core/saving/concurrency#native-database-generated-concurrency-tokens)).
- **Alternatives:** an explicit `[ConcurrencyCheck]` column the code changes on every save (application-managed), or on SQL Server a `[Timestamp] byte[]` that maps to `rowversion` (same Learn page).
- **Database:** Postgres in a Testcontainers container, created with `EnsureCreated`. A real app uses [migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/).

```csharp
[Timestamp]
public uint Version { get; private set; } // Npgsql maps this to xmin

try
{
    await db.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateConcurrencyException)
{
    return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "The stock changed; try again");
}
```

## Trade-offs
- Every caller must handle the 409. The retry is **reload and reapply**: the client sends the request again, or the server reloads the item (`entry.ReloadAsync()` or a fresh context), calls `Reserve()` again and saves, a few times at most. This demo does no automatic retry, so the conflict stays visible.
- Under heavy contention on one row (a flash sale) most writers lose and retry. A pessimistic lock (`SELECT … FOR UPDATE`) or an atomic `UPDATE … SET "Available" = "Available" - 1 WHERE "Available" > 0` may serve better there.
- `xmin` costs nothing to add but is Postgres-only; a `[ConcurrencyCheck]` column is portable but the code must change it on every save.

## When NOT to use it
- Data only one writer ever changes (a user's own preferences), or append-only data: there is nothing to overwrite.
- Constant contention on a single row: use a lock, a queue or an atomic `UPDATE` instead of retry storms.

## Junior vs senior vs architect view
- **Junior:** reads, changes and saves, and trusts that "the database handles concurrency". It does, but only for one statement at a time.
- **Senior:** spots the read-modify-write on shared data (stock, balances, approvals), adds a concurrency token, and designs the 409 and the retry.
- **Architect:** decides where consistency boundaries sit: one aggregate per transaction with optimistic checks inside it, reservations and sagas across services.

## Interview questions
1. **What is a lost update?** Two transactions read the same row, and the second write overwrites the first without knowing it. READ COMMITTED does not prevent it.
2. **How does EF Core detect the conflict?** It puts the original token in the `UPDATE`'s `WHERE`; 0 affected rows means someone changed the row, and `SaveChanges` throws `DbUpdateConcurrencyException`.
3. **Optimistic or pessimistic?** Optimistic when conflicts are rare and a retry is cheap; pessimistic (`FOR UPDATE`) when the same row is contended all the time.
4. **Why `xmin` on Postgres?** A system column that changes on every update: a free version with no schema change. The cost: it ties the model to Postgres; elsewhere use `rowversion` or a `[ConcurrencyCheck]` column.
5. **What do you return to the client?** A 409 problem saying the data changed, so the client reloads and decides; never a silent last-write-wins.

## Proof in this repo
`ProofTests.Without_version_check_two_parallel_reservations_oversell` runs the naive app (`NaiveInventoryApi`, no token) and `ProofTests.With_version_check_second_reservation_gets_conflict` runs the demo's real `Program.cs` through `WebApplicationFactory`, each with one keyboard in stock and two `POST`s in parallel. A test-owned `SaveChangesInterceptor` holds both saves until both requests have read the item, so the race happens every run, with no hook in the app. Without the token both get 200 and `Available` ends at 0; with it, one gets 200, the other a 409 "The stock changed; try again", and `Available` ends at 0.

## Learn more
- [MS Docs: EF Core concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)
- [Npgsql: Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html)
