# What .NET 11, EF Core and Testcontainers facts do the M3 demos depend on? (checked 2026-12-04)

Research for [#60](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/60), a child of the M3 map [#59](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/59). It answers the ticket's six questions for the Postgres demos #13 Repository vs DbContext, #6 CQRS and #15 Optimistic concurrency (and #14 Specification where it touches EF Core).

**How it was checked.** Each claim cites a primary source: Microsoft Learn, the Npgsql EF Core docs and tagged source, the Testcontainers for .NET docs and tagged source, xunit.net, the NuGet registration API, and the `actions/runner-images` readme. On top of that I ran a throwaway test project (outside the repo) on the **installed SDK 11.0.100** with the repo's settings (`net11.0`, `Nullable`, `TreatWarningsAsErrors`, MTP runner in `global.json`), using `xunit.v3` 4.0.3, `Microsoft.EntityFrameworkCore` 11.0.0, `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0 and `Testcontainers.PostgreSql` 4.17.0 against `postgres:18-alpine` on Docker Desktop 29.9.2. It built clean and both tests passed. Rows marked **Observed** come from that run.

## 1. EF Core and Npgsql provider versions for .NET 11

| Package | Version | Published | Targets / key dependencies | Source |
|---|---|---|---|---|
| `Microsoft.EntityFrameworkCore` | **11.0.0** | 2026-11-10 | `net11.0` only | [NuGet](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore/11.0.0) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | **11.0.0** | 2026-11-20 | `net11.0`; depends on EF Core and EF Core Relational `[11.0.0, 12.0.0)`, `Npgsql >= 11.0.0` | [NuGet](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/11.0.0), [GitHub release v11.0.0](https://github.com/npgsql/efcore.pg/releases/tag/v11.0.0) |
| `Npgsql` (ADO.NET, pulled in transitively) | 11.0.0 | 2026-11-20 | | [NuGet](https://www.nuget.org/packages/Npgsql/11.0.0) |

- **EF Core 11 requires .NET 11** to build and run; it does not run on earlier .NET. Source: [Learn: What's new in EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew).
- **.NET 11 is STS**, released 2026-11-10, supported until 2028-11-14 (the same end date as .NET 10 LTS). Source: [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).
- Only the provider package needs a `PackageVersion` entry: it brings EF Core 11.0.0 and Npgsql 11.0.0 transitively. Add `Microsoft.EntityFrameworkCore` explicitly only if a demo's main project must reference EF Core without the provider (for example a domain project in #13).
- **Npgsql EF 11 breaking changes that touch M3** ([release notes 11.0](https://www.npgsql.org/efcore/release-notes/11.0.html)):
  - It **assumes PostgreSQL 16 or later by default** (was 14). Pin a 16+ image. Override with `o.SetPostgresVersion(...)` only for older servers.
  - Serialization failures (`40001`) and deadlocks (`40P01`) during `SaveChanges` now surface as `DbUpdateConcurrencyException` (inner `PostgresException`). Relevant to #15's note if it mentions the isolation-level alternative.
  - `NpgsqlServiceCollectionExtensions` was renamed `NpgsqlEntityFrameworkServiceCollectionExtensions`; `AddNpgsql<T>()` call sites don't change.
- **PostgreSQL image:** supported majors are 15 to 19; 19.0 shipped 2026-11-19, 18 is at 18.7 ([postgresql.org versioning](https://www.postgresql.org/support/versioning/)). `postgres:18-alpine` exists on [Docker Hub](https://hub.docker.com/_/postgres/tags) and was **Observed** working. Recommendation: pin `postgres:18-alpine` (mature, above Npgsql's 16 floor, small).
- No EF Core 11 feature changes `AsNoTracking`, `ToQueryString`, `LogTo`, interceptors or concurrency tokens. EF 11 adds `MaxByAsync`/`MinByAsync`, better to-one join SQL and other items listed on the what's-new page, none of which M3 needs.

## 2. Testcontainers.PostgreSql and sharing a container with xUnit v3

**Packages** (all published 2026-11-16, [NuGet registration](https://www.nuget.org/packages/Testcontainers.PostgreSql/4.17.0)):

| Package | Version | Notes |
|---|---|---|
| `Testcontainers.PostgreSql` | **4.17.0** | Targets `netstandard2.0/2.1`, `net8.0`, `net9.0`, `net10.0`; runs on net11.0 (**Observed**). Depends on `Testcontainers >= 4.17.0`. |
| `Testcontainers` | 4.17.0 | Transitive. Uses `Docker.DotNet.Enhanced` 4.3.3. |
| `Testcontainers.XunitV3` | 4.17.0 | Optional. Depends on `xunit.v3.extensibility.core >= 3.2.2`. Not tested with the repo's xunit.v3 4.0.3. |

Release cadence is roughly monthly (4.12.0 in May 2026 to 4.17.0 in November 2026).

**Gotcha: the parameterless builder is obsolete.** In 4.17.0, `new PostgreSqlBuilder()` and the `PostgreSqlBuilder.PostgreSqlImage` constant (`postgres:15.1`) carry `[Obsolete]`, so with `TreatWarningsAsErrors` they **break the build**. Use the image overload: `new PostgreSqlBuilder("postgres:18-alpine").Build()`. Source: [`PostgreSqlBuilder.cs` at tag 4.17.0](https://github.com/testcontainers/testcontainers-dotnet/blob/4.17.0/src/Testcontainers.PostgreSql/PostgreSqlBuilder.cs), [Postgres module docs](https://dotnet.testcontainers.org/modules/postgres/). The docs also say to always pin the image tag ([xUnit.net page](https://dotnet.testcontainers.org/test_frameworks/xunit_net/)).

**Sharing options in xUnit v3** ([xunit.net: Shared context](https://xunit.net/docs/shared-context)):

| Scope | How | Lifetime | Fit for M3 |
|---|---|---|---|
| Class fixture | `IClassFixture<T>` on the test class, fixture in the constructor | One per test class | Good when a demo has one `ProofTests` class (the repo's rule). |
| Collection fixture | `[CollectionDefinition]` + `ICollectionFixture<T>`, `[Collection]` on each class | One per collection; classes in it don't run in parallel | Only if several classes share one database. |
| Assembly fixture (**new in v3**) | `[assembly: AssemblyFixture(typeof(T))]`, then constructor injection or `TestContext.Current.GetFixture<T>()` | One per test assembly | Simplest "one container per demo". The instance must tolerate parallel use. |

Async start/stop goes through `IAsyncLifetime` (`ValueTask InitializeAsync()` / `ValueTask DisposeAsync()`); constructors can't be async.

`Testcontainers.XunitV3` offers base classes for the same thing: `ContainerTest<TBuilder,TContainer>` (one container per test), `ContainerFixture<TBuilder,TContainer>` (class or assembly fixture) and `DbContainerTest`/`DbContainerFixture` for ADO.NET ([docs](https://dotnet.testcontainers.org/test_frameworks/xunit_net/)). They hide the start/stop lifecycle, which is the part a learner should see.

**Recommendation:** a hand-written fixture of about ten lines implementing `IAsyncLifetime` that builds `PostgreSqlContainer`, used as a **class fixture** on `ProofTests` (or an assembly fixture if a demo has more than one test class). Skip `Testcontainers.XunitV3`: one fewer package, and its xunit-version pairing with 4.0.3 is untested. **Observed:** this shape (as an assembly fixture) ran on SDK 11.0.100 with MTP; the first test run pulled the image in about 25 s, container start to ready took about 5 s. Testcontainers also starts its Ryuk resource-reaper container, which removes containers if the test process dies.

## 3. `xmin` as a concurrency token in Npgsql EF 11

**Mapping:** a `uint` property configured as a row version. Either:

```csharp
[Timestamp]
public uint Version { get; set; }
// or, in OnModelCreating:
modelBuilder.Entity<Product>().Property(p => p.Version).IsRowVersion();
```

Source: [Npgsql: Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html). The provider's model-finalizing convention maps any `uint` property that is `ValueGenerated.OnAddOrUpdate` + concurrency token with store type `xid` to the column name `xmin` ([`NpgsqlPostgresModelFinalizingConvention.cs` at v11.0.0, `ProcessRowVersionProperty`](https://github.com/npgsql/efcore.pg/blob/v11.0.0/src/EFCore.PG/Metadata/Conventions/NpgsqlPostgresModelFinalizingConvention.cs)). **Observed:** column `xmin`, type `xid`; `EnsureCreated` creates no extra column (xmin is a system column); the generated update is

```sql
UPDATE "Products" SET "Stock" = @p0
WHERE "Id" = @p1 AND xmin = @p2
RETURNING xmin;
```

and the tracked entity's `Version` changes after `SaveChanges`.

**`UseXminAsConcurrencyToken` is gone.** It was marked `[Obsolete]` in 7.0 ("Use EF Core's standard IsRowVersion() or [Timestamp]") ([release notes 7.0](https://www.npgsql.org/efcore/release-notes/7.0.html)), still present but obsolete in v8.0.0, and **removed from v9.0.0 onward** (absent from `NpgsqlEntityTypeBuilderExtensions.cs` at [v9.0.0](https://github.com/npgsql/efcore.pg/blob/v9.0.0/src/EFCore.PG/Extensions/BuilderExtensions/NpgsqlEntityTypeBuilderExtensions.cs), v10.0.0 and v11.0.0; the 9.0 release notes don't mention the removal). Many blog posts still show it; it will not compile on 11.

**Exception on conflict:** `DbUpdateConcurrencyException` (namespace `Microsoft.EntityFrameworkCore`), because the `UPDATE` affects 0 rows. Source: [Learn: Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency). **Observed** message: "The database operation was expected to affect 1 row(s), but actually affected 0 row(s); data may have been modified or deleted since entities were loaded." The same exception is thrown for a delete of a concurrently changed row, not for inserts.

The explicit-version-column alternative the brief mentions is EF's application-managed token: `[ConcurrencyCheck]` / `IsConcurrencyToken()` on a property the code changes itself on every save (same Learn page). SQL Server's `rowversion` is `[Timestamp] byte[]` (same page) — useful for #15's note.

## 4. Capturing the SQL EF Core sends (for #6's proof)

Three options, from Learn's [logging and interception overview](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/):

| Option | What it gives | Fit |
|---|---|---|
| **`LogTo` filtered to `RelationalEventId.CommandExecuted`** ([Simple logging](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/simple-logging)) | One message per command actually executed, with the SQL text. No extra package. | **Recommended.** Proves both "one command" (count) and "only the projected columns" (text). |
| `ToQueryString()` ([API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.entityframeworkqueryableextensions.toquerystring)) | The SQL for a query, **without executing it**; "intended only for use in debugging". | Shows the column list, but can't prove how many commands ran. Good for the note. |
| `DbCommandInterceptor.ReaderExecuting` ([Interceptors](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors)) | The `DbCommand` before execution; can modify or suppress it. | Works, but Learn says logging is the better tool for seeing SQL; interceptors are for changing operations. More code. |

**Observed** working shape (the test owns the list; the demo's code stays unaware of it):

```csharp
var sql = new List<string>();
var options = new DbContextOptionsBuilder<CatalogDb>()
    .UseNpgsql(container.GetConnectionString())
    .LogTo(sql.Add, [RelationalEventId.CommandExecuted], LogLevel.Information)
    .Options;
// … run the AsNoTracking projection …
Assert.Single(sql);                          // one command
Assert.DoesNotContain("Description", sql[0]); // only projected columns
Assert.Empty(db.ChangeTracker.Entries());    // nothing tracked
```

The logged message is the whole multi-line log entry (event header + parameters + SQL), so assert with `Contains`/`DoesNotContain` on column names, not string equality. For the projection it contained `SELECT p."Name", p."Price" FROM "Products" AS p`; the naive tracked read contained every column plus `xmin`, and `ChangeTracker.Entries()` had one entry. Note that the `LogTo` callback sees every command the context runs, so give the measured query a fresh context. `EnableSensitiveDataLogging()` is not needed (parameter values aren't asserted).

## 5. GitHub `ubuntu-24.04` runners and Testcontainers

- The current `ubuntu-24.04` image (version 20261122.23.1) ships **Docker Client and Server 28.0.4**, Docker Compose 2.38.2 and Buildx 0.39.1, and **.NET SDK 11.0.100** alongside 8, 9 and 10. Source: [runner-images: Ubuntu2404-Readme.md](https://github.com/actions/runner-images/blob/main/images/ubuntu/Ubuntu2404-Readme.md).
- Testcontainers: "To use Testcontainers in your CI/CD environment, you only require Docker installed", and GitHub-hosted runners have the same configuration as Microsoft-hosted agents, which come with Docker pre-installed and "no need for any additional configuration". Windows agents use the Windows Docker engine and **cannot run Linux containers**. Source: [Testcontainers: Continuous Integration](https://dotnet.testcontainers.org/cicd/).
- **Answer: yes, no extra CI setup** on `ubuntu-24.04` (no service containers, no Docker install step). This matches ADR 0002's "CI runs on `ubuntu-*` runners". The only cost is the image pull on each run. Not verified here: an actual run on GitHub (this check ran on Docker Desktop locally).

## 6. Dead, deprecated or renamed things the brief still names (#6, #13, #14, #15)

| Named in | Item | Status (2026-12-04) | Source |
|---|---|---|---|
| Brief 6, #15 | Postgres `xmin` | Alive; map with `uint` + `[Timestamp]`/`IsRowVersion()`. `UseXminAsConcurrencyToken` is **removed** (not named by the brief, but the usual search result). | Section 3 |
| Brief 6, #15 | SQL Server `rowversion` | Alive, `[Timestamp] byte[]`. | [Learn](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) |
| Brief 6, #6 | `AsNoTracking` projections | Unchanged in EF 11. | [What's new in EF 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew) |
| Brief 6, #6 | Dapper (optional) | Alive: **2.1.100**, 2026-11-20, targets up to `net10.0`, not deprecated. | [NuGet](https://www.nuget.org/packages/Dapper) |
| Brief 6, #13/#14 | EF Core `DbContext` / `DbSet` | Unchanged. | — |
| Patterns list, #14 | `Ardalis.Specification` (note mention) | Alive: **10.0.0**, 2026-11-24, targets `net11.0`; `Ardalis.Specification.EntityFrameworkCore` 10.0.0 depends on EF Core `>= 11.0.0`. Not deprecated. | [NuGet](https://www.nuget.org/packages/Ardalis.Specification) |
| Brief 6, tests | Testcontainers | Alive (4.17.0); **parameterless module builders are obsolete** (build break under `TreatWarningsAsErrors`). | Section 2 |
| Patterns list, #6/#13 links | eShopOnContainers e-book pages (`docs.microsoft.com/dotnet/architecture/microservices/...`) | The old `docs.microsoft.com` URL redirects and resolves (HTTP 200) on learn.microsoft.com. Content is the older e-book; fine as a link. | HTTP check |

Nothing in section 6 is dead. No ADR is needed.

## For the map (#59)

- **Packages to add, each by the first demo that needs it:** `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0 (brings EF Core 11.0.0), `Microsoft.EntityFrameworkCore` 11.0.0 only if a project needs EF without the provider, `Testcontainers.PostgreSql` 4.17.0. No SQL-capture package is needed (`LogTo` is built in). Skip `Testcontainers.XunitV3`.
- **Pin the image** to `postgres:18-alpine` and use `new PostgreSqlBuilder("postgres:18-alpine")`; the parameterless builder fails the build.
- **#15 spec:** `uint Version` with `[Timestamp]` (or `IsRowVersion()`), conflict = `DbUpdateConcurrencyException`. The note should warn that `UseXminAsConcurrencyToken` from older posts no longer exists.
- **#6 spec:** `LogTo(..., [RelationalEventId.CommandExecuted], LogLevel.Information)` into a test-owned list, plus `ChangeTracker.Entries()` empty; `ToQueryString()` for the note.
- **Container sharing:** a hand-written `IAsyncLifetime` fixture as a class fixture on `ProofTests`; the spec can say "assembly fixture" if a demo has several test classes.
