# 01 · DI & lifetimes

Shows a captive dependency: a singleton `OrderPlacementService` holding the scoped `OrderingUnitOfWork`, so two requests share one unit of work. Scope validation catches it at startup; the correct lifetimes in `AddOrdering` pass.

Run: `dotnet test --project demos/01-dependency-injection/DependencyInjection.Tests`

[Pattern note](../../docs/patterns/01-dependency-injection.md) · [Guide row](../../PATTERN-GUIDE.md#configuration--wiring) · [Proof test](DependencyInjection.Tests/ProofTests.cs)
