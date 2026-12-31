# 01 · Dependency Injection & service lifetimes

**Category:** Composition and configuration · **Demo:** [`demos/01-dependency-injection/`](../../demos/01-dependency-injection/) · **Guide:** [Configuration & wiring](../../PATTERN-GUIDE.md#configuration--wiring)

## In one sentence
Classes receive their dependencies through the constructor, and the container decides how long each one lives (singleton, scoped or transient), so a service must never live longer than what it holds.

## The problem
`OrderPlacementService` has no fields of its own, so someone registers it as a singleton. It takes the scoped `OrderingUnitOfWork` (a `DbContext` in real code). The first request creates the singleton and its unit of work; every later request reuses both. Request two sees request one's pending orders, and two parallel requests share one non-thread-safe context. Nothing fails at startup in Production, because scope validation is off outside Development.

## How it looks in .NET
- `IServiceCollection` with `AddSingleton`, `AddScoped` and `AddTransient`; `IServiceScope` is one request in ASP.NET Core.
- `ServiceProviderOptions.ValidateScopes` and `ValidateOnBuild` reject a scoped service consumed by a singleton. ASP.NET Core turns both on in Development only.
- In the demo: `OrderingRegistration.AddOrdering` holds the two `// PATTERN:` lifetime lines; the naive singleton registration is in `DependencyInjection.Tests/Naive/`.

```csharp
services.AddScoped<OrderingUnitOfWork>();      // one per request
services.AddScoped<OrderPlacementService>();   // not singleton: it holds the unit of work

var validating = new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true };
services.BuildServiceProvider(validating);     // a captive dependency throws here, at startup
```

## Trade-offs
- Scoped and transient services cost an allocation per request or per resolve; singletons are cheaper but must be thread-safe and must hold only singletons.
- Turning a service from singleton to scoped spreads: everything that holds it must become scoped or transient too.
- Validation costs some startup time, which is why it is off by default outside Development. Turn it on in tests (or in all environments) so the check still runs in CI.

## When NOT to use it
- A singleton that really needs scoped work (a background `IHostedService`, like the worker in [#23](23-background-queue.md) once it needs a `DbContext`) should not take the scoped service in its constructor: inject `IServiceScopeFactory` and create a scope per unit of work. For EF Core, `IDbContextFactory<T>` (available since EF Core 5) creates a fresh context per unit of work without a scope.
- Value objects and small pure helpers don't need the container: `new` them up.
- Keyed services (.NET 8+) and factory registrations solve "which implementation" questions, not lifetime ones; reach for them only when one interface has several implementations.

## Junior vs senior vs architect view
- **Junior:** registers everything as a singleton, or uses a static `Instance`, because "it has no state". Grows out of [Singleton](00-prerequisites.md#singleton-and-why-di-replaces-it).
- **Senior:** picks each lifetime on purpose, spots a captive dependency in review, and turns on `ValidateOnBuild` so the container proves it.
- **Architect:** treats the composition root as a boundary: each module registers itself (`AddOrdering`), and lifetimes follow the unit of work across HTTP requests, messages and background jobs.

## Interview questions
1. **What is a captive dependency?** A longer-lived service holding a shorter-lived one, typically a singleton holding a scoped `DbContext`. The scoped instance lives as long as the singleton and is shared across requests and threads.
2. **How do you find one?** `ValidateScopes` and `ValidateOnBuild` throw at build time ("Cannot consume scoped service … from singleton …"). They are on by default only in Development, so a test should build the container with them on.
3. **How does a background service use a `DbContext`?** It injects `IServiceScopeFactory`, creates a scope per unit of work and resolves the context from it, or uses `IDbContextFactory<T>`.
4. **When do you choose transient over scoped?** Transient for cheap, stateless objects where sharing gives no benefit; scoped when work in one request must share state, such as one `DbContext` per request.
5. **What are keyed services?** .NET 8 lets you register several implementations under a key and inject one with `[FromKeyedServices("key")]`. Before that you needed a factory or a `Func<string, T>` delegate. Libraries such as Scrutor add assembly scanning and decoration, not keyed resolution.

## Proof in this repo
`ProofTests.Without_correct_lifetimes_singleton_captures_scoped_unit_of_work` builds the naive registration with default options: it builds, the service in two scopes holds the same `UnitOfWork` (`Assert.Same`), and the second request sees the first request's order. `ProofTests.With_correct_lifetimes_each_request_gets_its_own_unit_of_work` builds `AddOrdering` with `ValidateScopes` and `ValidateOnBuild`: the service in two scopes holds different `UnitOfWork` instances (`Assert.NotSame`), the second request sees only its own order, and the same options make the naive registration throw at build time.

## Learn more
- [MS Docs: Dependency injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [MS Docs: Scope validation](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection#scope-validation)
- [MS Docs: Use scoped services within a BackgroundService](https://learn.microsoft.com/en-us/dotnet/core/extensions/scoped-service)
