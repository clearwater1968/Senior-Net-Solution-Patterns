# 13 · Repository vs DbContext

**Category:** Domain and data · **Demo:** [`demos/13-repository-vs-dbcontext/`](../../demos/13-repository-vs-dbcontext/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
A repository per aggregate root loads and saves the whole aggregate in one place, behind an interface shaped like a collection; EF Core's `DbContext` already is a unit of work with a repository per `DbSet`, so the senior question is not "how" but "is the extra layer worth it here?".

## The problem
Confirming an order checks that it has lines. A handler that queries `DbContext` directly writes `db.Orders.SingleAsync(o => o.Id == id)` and forgets `Include(o => o.Lines)`. EF Core does not load related data unless asked ([Learn: Eager loading](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)), so the order arrives with an empty list and `Confirm()` rejects an order that has two lines in the database. It compiles, and the handler that confirms orders is not the one that broke: it is the next handler someone writes with its own query. The opposite trap is just as common: a repository method for every screen, so the repository grows into a second, weaker query language.

## How it looks in .NET
- **Repository version:** `IOrderRepository` (`GetAsync`, `Add`) and `IUnitOfWork` (`SaveChangesAsync`). `OrderRepository.GetAsync` always includes the lines: that `Include` is the `// PATTERN:` line. `ConfirmOrderWithRepository` knows only the two interfaces.
- **DbContext version:** `ConfirmOrderWithDbContext` queries `OrderingDbContext` directly, with its own `Include`.
- **`DbContext` is already a unit of work:** the [`DbContext` API docs](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbcontext) call it "a combination of the Unit Of Work and Repository patterns", and one `SaveChanges` runs in one transaction ([Learn](https://learn.microsoft.com/en-us/ef/core/saving/transactions)). So `OrderingDbContext` implements `IUnitOfWork` with no code: its `SaveChangesAsync` already matches.
- **Mapping:** `Order` keeps its lines in a private `_lines` field that EF Core fills ([Learn: Backing fields](https://learn.microsoft.com/en-us/ef/core/modeling/backing-field)). The lines are a plain one-to-many, not owned: owned types are loaded with their owner automatically ([Learn: Owned entity types](https://learn.microsoft.com/en-us/ef/core/modeling/owned-entities#querying-owned-types)), which would hide the forgotten `Include`.
- **Database:** Postgres in a Testcontainers container, one database per test, created with `EnsureCreated`. A real app uses [migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/) instead.

```csharp
// Repository version: the aggregate is loaded in one place, for every handler.
public Task<Order?> GetAsync(Guid orderId, CancellationToken ct = default) =>
    db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == orderId, ct);

// DbContext version: each handler writes its own query and must remember the lines.
var order = await db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == orderId, ct);
```

| | Repository version | DbContext version |
|---|---|---|
| Lines of code (no blanks or comments) | 28: two interfaces, `OrderRepository`, the handler | 12: the handler |
| Unit test of the handler | Stubs for the two interfaces, no database | A real database: `DbSet` queries can't be mocked and the in-memory provider is discouraged ([Learn](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)) |
| Where the `Include` lives | Once, in `OrderRepository.GetAsync` | In every handler that loads an order |

## Trade-offs
- The repository adds two interfaces and a class, and the repository itself still needs an integration test, because its `Include` is the part that matters.
- It hides EF Core's query power on purpose. Reads that need a projection or a filter go around it, straight to `DbContext` (#6's read side), instead of growing a method per screen.
- **No generic `IRepository<T>`:** it offers `GetById` for every entity, order lines included, so callers can bypass the root, and it cannot know which related data each aggregate needs, so "remember the `Include`" goes back to every caller. It wraps `DbSet<T>` and adds nothing.

## When NOT to use it
- Simple slices and CRUD screens with no aggregate rules: use `DbContext` directly; the repository only adds files.
- Read-only queries: project from `DbContext` with `AsNoTracking`; a repository returns whole aggregates you don't need.

## Junior vs senior vs architect view
- **Junior:** wraps `DbContext` in a generic `IRepository<T>` and a `UnitOfWork` class because a template did.
- **Senior:** knows `DbContext` already is both, uses it directly for simple slices, and adds a repository per aggregate root where loading the whole aggregate in one place pays off.
- **Architect:** decides where persistence boundaries fall: each service or module owns its `DbContext` and aggregates, and no other module reaches into its tables.

## Interview questions
1. **Isn't `DbContext` already a repository and unit of work?** Yes: `DbSet<T>` is collection-like and `SaveChanges` commits tracked changes in one transaction. A repository on top is justified only by what it adds: aggregate loading in one place, an interface that hides EF Core from the domain, or unit tests with fakes.
2. **Why not a generic `IRepository<T>`?** It exposes non-root entities, knows nothing about each aggregate's related data, and duplicates `DbSet<T>` with fewer features.
3. **How do you test each version?** Repository: the handler with stubs, the repository against a real database. DbContext: the handler against a real database (Testcontainers), not EF's in-memory provider, which behaves differently. This demo tests both against Postgres.
4. **Where do queries go if you use repositories?** Reads that return DTOs skip the repository and query `DbContext` with projections; repositories are for loading aggregates you are about to change.

## Proof in this repo
`ProofTests.Repository_version_confirms_the_order` and `ProofTests.DbContext_version_confirms_the_order` seed the same order with two lines, confirm it through each handler, and read it back in a fresh context: both save the same state, confirmed with both lines intact. `ProofTests.DbContext_query_that_forgets_include_rejects_a_valid_order` writes the query without `Include(o => o.Lines)` in the test itself: the order loads with no lines and `Confirm()` throws `order-has-no-lines`. That is the mistake the repository rules out.

## Learn more
- [MS e-book: Persistence layer design](https://learn.microsoft.com/en-us/dotnet/standard/microservices-architecture/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design)
- [Milan Jovanović: Repository pattern (for)](https://milanjovanovic.tech/blog/repository-pattern-csharp)
- [Gunnar Peipman: No need for repositories (against)](https://dev.to/gpeipman/no-need-for-repositories-and-unit-of-work-with-entity-framework-core-48mh)
- [Learn: Entity Framework Core](https://learn.microsoft.com/ef/core/)
