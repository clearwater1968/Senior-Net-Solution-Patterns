# 06 · CQRS

Shows the two sides of the catalogue against one Postgres database: the command `ChangeProductPrice` loads a tracked `Product` and saves it, and the query `GetCatalogue` is an `AsNoTracking` projection into `CatalogueItem`. Both reads return the same catalogue; the naive read loads every column, `Description` included, and tracks every product.

Prerequisite: Docker Desktop (Linux containers) running. Run: `dotnet test --project demos/06-cqrs/Cqrs.Tests`

[Pattern note](../../docs/patterns/06-cqrs.md) · [Guide row](../../PATTERN-GUIDE.md#performance) · [Proof test](Cqrs.Tests/ProofTests.cs)
