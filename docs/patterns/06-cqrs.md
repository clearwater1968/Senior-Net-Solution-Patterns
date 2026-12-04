# 06 · CQRS

**Category:** Application flow and structure · **Demo:** [`demos/06-cqrs/`](../../demos/06-cqrs/) · **Guide:** [Performance](../../PATTERN-GUIDE.md#performance)

## In one sentence
Commands change state through the domain model (tracked entities, their rules, `SaveChanges`), and queries take their own lean path to a DTO (`AsNoTracking` projections), over the **same** database.

## The problem
The catalogue page lists names and prices. The easy read reuses the write model: `db.Products.ToListAsync()`, then map to the page's shape. The page looks right, so nothing fails, but every request selects every column, including a long `Description` the page never shows, and puts every product into the change tracker for changes that never come. The cost grows with the catalogue and shows up as slow pages and memory pressure, not as a bug.

## How it looks in .NET
- **Command:** `ChangeProductPrice` loads a tracked `Product`, calls `product.ChangePrice(...)` and `SaveChangesAsync`. EF Core detects the change and writes it ([Learn: Change tracking](https://learn.microsoft.com/en-us/ef/core/change-tracking/)).
- **Query:** `GetCatalogue` projects with `AsNoTracking().Select(p => new CatalogueItem(p.Name, p.Price))`; that projection is the `// PATTERN:` line. Both sides share `CatalogueDbContext` and one table: no mediator, no read model.
- **Tracking:** a result with no entity types isn't tracked at all, so the projection alone already skips the tracker; `AsNoTracking` states the intent and keeps it true if someone later returns an entity ([Learn: Tracking vs. no-tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking#tracking-and-custom-projections)).
- **Seeing the SQL:** the proof captures executed commands with `LogTo(..., [RelationalEventId.CommandExecuted], ...)` ([Learn: Simple logging](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/simple-logging)). While writing a query, `ToQueryString()` returns the SQL it would run, for debugging, without running it ([Learn: ToQueryString](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.entityframeworkqueryableextensions.toquerystring), [Learn: EF Core 5.0 simple logging and diagnostics](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-5.0/whatsnew#simple-logging-and-improved-diagnostics)), so it can't prove how many commands ran; the proof doesn't use it. The comment in the code below is what it prints for the catalogue query on Npgsql.
- **Database:** Postgres in a Testcontainers container, one database per test, created with `EnsureCreated`. A real app uses [migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/).

```csharp
// Command: the write model, tracked, changed through its method.
var product = await db.Products.SingleOrDefaultAsync(p => p.Id == productId, ct) ?? throw ...;
product.ChangePrice(newPrice);
await db.SaveChangesAsync(ct);

// Query: only what the page shows. For this query, ToQueryString() prints:
//   SELECT p."Name", p."Price"
//   FROM "Products" AS p
//   ORDER BY p."Name"
await db.Products
    .AsNoTracking()
    .OrderBy(p => p.Name)
    .Select(p => new CatalogueItem(p.Name, p.Price))
    .ToListAsync(ct);
```

## Trade-offs
- Two shapes per concept: a screen change means a DTO and query change, not just a new property on the entity.
- The read skips the entity, so any rule the entity enforces on reads (a computed price, a visibility rule) must be written in the query or a specification (#14).
- Projecting only what you need is EF Core's own performance advice ([Learn: Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying#project-only-properties-you-need)); the next steps up cost more:
  - **A no-tracking read context:** `UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)` on a context used only for reads ([Learn](https://learn.microsoft.com/en-us/ef/core/querying/tracking#no-tracking-queries)).
  - **Dapper** for hand-written SQL on hot reads (mention only; not in this demo).
  - **A separate read database** fed from the write side: eventual consistency, a sync process and a second store to run. That is an architect-level decision.

## When NOT to use it
- Plain CRUD screens where the page shows the whole entity: a separate query type adds files for no saving.
- Not as a reason for two databases: one database keeps every read consistent with the last write, which the proof relies on (the changed price shows at once).

## Junior vs senior vs architect view
- **Junior:** loads entities for every screen and maps them in memory, or hears "CQRS" and reaches for MediatR, two databases and events.
- **Senior:** keeps one database and one `DbContext`, sends writes through the domain model and reads through projections, and checks the SQL a read runs.
- **Architect:** decides when a read store of its own is worth eventual consistency and the sync it needs, for example when read load or read shape differs a lot from the writes.

## Interview questions
1. **Does CQRS need two databases?** No. Separating commands from queries in code already pays off; a separate read store is a later, costly step that brings eventual consistency.
2. **Why `AsNoTracking` on a read?** Tracking keeps a snapshot of every loaded entity to detect changes. A read never saves, so that work and memory are wasted. A projection to a DTO is not tracked anyway; `AsNoTracking` makes the intent explicit.
3. **What does a projection buy over loading entities and mapping?** The SQL selects only the projected columns, so wide columns never leave the database, and no entities are materialised.
4. **How do you check what SQL a query runs?** `ToQueryString()` while writing it; `LogTo` or an interceptor to see what actually executes, and how often.
5. **Is CQRS the same as a mediator?** No. A mediator (#7) is one way to dispatch commands and queries; CQRS is the split itself, and this demo has no mediator.

## Proof in this repo
`ProofTests.Without_cqrs_catalogue_read_tracks_products_and_loads_every_column` and `ProofTests.With_cqrs_catalogue_read_is_one_untracked_select_of_projected_columns` both seed three products, change the mouse's price with `ChangeProductPrice`, and read the catalogue in a fresh context that logs every executed command. Both return the same catalogue, new price included. The naive read (`Naive/NaiveGetCatalogue`) runs SQL that selects `"Description"` and leaves 3 entries in the change tracker; `GetCatalogue` runs exactly one command without `"Description"` and tracks nothing.

## Learn more
- [Azure: CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs)
- [MS e-book: CQRS in eShopOnContainers](https://docs.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/eshoponcontainers-cqrs-ddd-microservice)
- [Learn: Tracking vs. no-tracking queries](https://learn.microsoft.com/en-us/ef/core/querying/tracking)
