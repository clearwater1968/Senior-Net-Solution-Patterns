# 01 · DI & lifetimes

## Quick memo: the essence of the pattern

A class receives what it needs through its constructor, and the container decides how long each object lives. The one rule to remember: **a service must never live longer than what it holds.**

| Lifetime | One instance per | May safely hold |
|---|---|---|
| Singleton | application | singletons |
| Scoped | scope (one HTTP request) | scoped services and singletons |
| Transient | each time it is asked for | anything that lives at least as long as whoever uses it |

Breaking the rule is called a **captive dependency**: the longer-lived service keeps the shorter-lived one alive, and every request shares it.

## What the demo shows

`OrderPlacementService` holds an `OrderingUnitOfWork`, which stands in for a `DbContext`: it collects one request's pending orders. Both registrations below use the same two classes; only one lifetime differs.

| | `OrderingUnitOfWork` | `OrderPlacementService` | Request 2 sees |
|---|---|---|---|
| Naive: `AddNaiveOrdering` | scoped | **singleton** | `ORD-1` and `ORD-2` |
| Correct: `AddOrdering` | scoped | **scoped** | `ORD-2` |

Run: `dotnet test --project demos/01-dependency-injection/DependencyInjection.Tests`

[Pattern note](../../docs/patterns/01-dependency-injection.md) · [Guide row](../../PATTERN-GUIDE.md#configuration--wiring) · [Proof test](DependencyInjection.Tests/ProofTests.cs)

## Diagrams

In the first two diagrams, green lives as long as the application, orange as long as one request, and red is the captive dependency.

### Without correct lifetimes

The service is a singleton, so it is created once, together with the unit of work it holds. The unit of work is registered as scoped, but it now lives as long as the service, and both requests add to it.

```mermaid
flowchart LR
    subgraph app["Application lifetime"]
        service("<b>OrderPlacementService</b><br/>Singleton")
        uow("<b>OrderingUnitOfWork</b><br/>registered as Scoped, but captured<br/>pending: ORD-1, ORD-2")
    end
    r1("Request 1<br/>places ORD-1") --> service
    r2("Request 2<br/>places ORD-2") --> service
    service -->|"holds for good"| uow

    classDef external fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    classDef singleton fill:#dcfce7,stroke:#16a34a,color:#111827
    classDef captive fill:#fee2e2,stroke:#dc2626,color:#111827
    class r1,r2 external
    class service singleton
    class uow captive
```

### With correct lifetimes

Both are scoped, so each request gets its own service and its own unit of work. Both are released when the request ends.

```mermaid
flowchart LR
    subgraph scope2["Request 2 (scope)"]
        s2("<b>OrderPlacementService</b><br/>Scoped") --> u2("<b>OrderingUnitOfWork</b><br/>Scoped<br/>pending: ORD-2")
    end
    subgraph scope1["Request 1 (scope)"]
        s1("<b>OrderPlacementService</b><br/>Scoped") --> u1("<b>OrderingUnitOfWork</b><br/>Scoped<br/>pending: ORD-1")
    end
    r1("Request 1<br/>places ORD-1") --> s1
    r2("Request 2<br/>places ORD-2") --> s2

    classDef external fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    classDef scoped fill:#ffedd5,stroke:#ea580c,color:#111827
    class r1,r2 external
    class s1,u1,s2,u2 scoped
```

### How the mistake is caught

The naive registration builds without an error unless validation is on. ASP.NET Core turns on `ValidateScopes` and `ValidateOnBuild` in Development only, so the proof test turns them on itself.

```mermaid
flowchart LR
    naive("AddNaiveOrdering") --> build{"Validation on?"}
    build -->|"No (Production default)"| silent("Builds without an error;<br/>requests share data")
    build -->|"Yes (Development, proof test)"| error("Fails at startup:<br/>Cannot consume scoped service")

    classDef neutral fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    classDef bad fill:#fee2e2,stroke:#dc2626,color:#111827
    classDef good fill:#dcfce7,stroke:#16a34a,color:#111827
    class naive,build neutral
    class silent bad
    class error good
```

## Does a factory fix it?

Only if it creates a new unit of work for each operation. The demo doesn't include these variants.

**No: registering the same singleton through a factory.** The factory runs once, so the service still captures one unit of work.

```csharp
services.AddSingleton<OrderPlacementService>(sp =>
    new OrderPlacementService(sp.GetRequiredService<OrderingUnitOfWork>()));
```

It also hides the mistake: `ValidateOnBuild` can't look inside a factory, so the container builds without an error. `ValidateScopes` still catches it, but only when the service is first resolved.

**Yes: injecting a factory that creates a scope per operation.** The singleton holds only the factory, which is safe to keep.

```csharp
public class OrderPlacementService(IServiceScopeFactory scopes)
{
    public void PlaceOrder(string orderNumber)
    {
        using var scope = scopes.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<OrderingUnitOfWork>();
        unitOfWork.Add(orderNumber);
        // Save here, before the scope ends.
    }
}
```

For EF Core, `IDbContextFactory<T>` does the same job for a `DbContext`.

**A trap:** a singleton `Func<OrderingUnitOfWork>` that calls `sp.GetRequiredService<OrderingUnitOfWork>()` looks like the second version but behaves like the first. Its `sp` is the application-wide provider, so every call returns the same instance.

| Situation | Use |
|---|---|
| A normal web request, as in this demo | A **scoped** service: simpler, and the whole request shares one unit of work |
| The service must be a singleton, such as a background worker | `IServiceScopeFactory` or `IDbContextFactory<T>` |

The scope factory has a cost: the constructor no longer shows that the service needs a unit of work, and separate calls can't be saved together.
