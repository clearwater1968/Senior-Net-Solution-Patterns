# 14 · Specification

**Category:** Domain and data · **Demo:** [`demos/14-specification/`](../../demos/14-specification/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
A business rule that decides which records qualify is written once, as a named object holding an expression, so every query that needs the rule takes it from the same place and the rule can be tested on its own.

## The problem
The Catalogue page for a category lists the products a customer can order and shows a count in its heading. The listing was written first and filters `p.IsActive && p.StockOnHand > 0`. The count was written later, by someone else, from memory: it checks only `p.IsActive`. Both compile, both look right on their own, and no test covers the pair. With five peripherals, one of them active but out of stock, the page lists 2 products under a heading that says 3. Every copy of a rule is a place it can drift, and nothing tells you when it does.

## How it looks in .NET
- `Specification<T>` (about 20 lines, no library): `ToExpression()` returns an `Expression<Func<T, bool>>`; `IsSatisfiedBy(T)` compiles it once and runs it on one object.
- A `Where(this IQueryable<T>, Specification<T>)` extension, so a query reads `products.Where(new AvailableToOrderSpecification())`.
- The rule is an `Expression`, not a `Func`, because a query provider reads the tree: EF Core translates the query, filter included, to SQL ([Learn: Expression trees](https://learn.microsoft.com/en-us/dotnet/csharp/advanced-topics/expression-trees/), [Learn: How queries work](https://learn.microsoft.com/en-us/ef/core/querying/how-query-works)). A `Func` is opaque code: called inside a `Where` on a `DbSet`, EF Core can't translate it and throws ([Learn: Client vs. server evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval)). The demo's tests use an in-memory list with `.AsQueryable()`, so the same tree runs as LINQ to Objects.
- `AvailableToOrderSpecification.cs` holds the one `// PATTERN:` line; `CatalogueQueries.Listing` and `CatalogueQueries.CountInCategory` both call `.Where(AvailableToOrder)`.

```csharp
public sealed class AvailableToOrderSpecification : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression() =>
        product => product.IsActive && product.StockOnHand > 0;
}

// Both catalogue queries, same rule:
products.Where(p => p.Category == category).Where(AvailableToOrder).OrderBy(p => p.Name).ToList();
products.Where(p => p.Category == category).Where(AvailableToOrder).Count();
```

## Trade-offs
- One more type per rule, and a reader must open it to see what a query filters on.
- The rule must stay translatable: anything EF Core can't turn into SQL (a call to your own method, a `Func`) breaks the query at run time, not at compile time ([Learn](https://learn.microsoft.com/en-us/ef/core/querying/client-eval#unsupported-client-evaluation)).
- Next steps the demo leaves out: `And`/`Or`/`Not` combinators (trees are immutable, so they build a new tree from the two, using an `ExpressionVisitor` to give both lambdas one parameter: [Learn: Translating expression trees](https://learn.microsoft.com/en-us/dotnet/csharp/advanced-topics/expression-trees/expression-trees-translating)), and includes, ordering and paging carried on the specification so a handler asks for "page 2 of available peripherals" by name. Each makes the base class bigger and closer to a query language of its own.
- [Ardalis.Specification](https://github.com/ardalis/Specification) gives all of that, plus an EF Core evaluator and a generic repository. Fine for a team that wants it; the hand-rolled core is about 20 lines.

## When NOT to use it
- The filter is used by one query only: a plain `Where` in that query is clearer, and you can extract a specification the day a second query needs the same rule.
- The "rule" is a one-off screen filter (search box, sort order) with no business meaning: it has nothing to keep in step.
- As a way to hide `DbContext` behind a generic repository by default: that is #13's decision, not this pattern's.

## Junior vs senior vs architect view
- **Junior:** copies the `Where` clause into each query that needs it, or puts it in a C# method that EF Core can't translate.
- **Senior:** names the business rule once as an expression, reuses it in every query, and unit-tests it with `IsSatisfiedBy` and no database.
- **Architect:** treats rules like "available to order" as domain vocabulary owned by one module, so reports, APIs and background jobs all ask the same question the same way.

## Interview questions
1. **Why an `Expression<Func<T, bool>>` and not a `Func<T, bool>`?** An expression is data a query provider can read and translate to SQL; a `Func` is compiled code, so EF Core can't translate it and the filter can't run in the database.
2. **How do you test a specification?** On its own: `IsSatisfiedBy` with a few objects on each side of the rule, no query and no database. The queries then only need to prove they use it.
3. **How would you combine two specifications?** An `And` specification that merges the two trees into one lambda with a shared parameter (an `ExpressionVisitor` swaps the parameter), so the result still translates.
4. **Specification or repository method like `GetAvailableProducts()`?** A method per rule bloats the repository and still hides the rule inside one query; a specification can be reused by any query and tested alone.

## Proof in this repo
`ProofTests.Without_specification_listing_and_count_disagree` runs `NaiveCatalogueQueries` over five peripherals (two orderable, one active with no stock, two inactive): the listing returns 2 and the count returns 3, because the count's copy of the rule checks only `IsActive`. `ProofTests.With_specification_listing_and_count_agree` runs `CatalogueQueries` over the same five: the listing is Keyboard and Mouse, and the count is 2. `ProofTests.Specification_alone_accepts_only_active_products_in_stock` calls `IsSatisfiedBy` on three products (active in stock, active out of stock, inactive) with no query: only the first is accepted.

## Learn more
- [Ardalis.Specification (GitHub)](https://github.com/ardalis/Specification)
- [Learn: Expression trees](https://learn.microsoft.com/en-us/dotnet/csharp/advanced-topics/expression-trees/)
- [Learn: How queries work (EF Core)](https://learn.microsoft.com/en-us/ef/core/querying/how-query-works)
- [Learn: Client vs. server evaluation (EF Core)](https://learn.microsoft.com/en-us/ef/core/querying/client-eval)
