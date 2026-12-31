# 04 · Decorator

## Quick memo: the essence of the pattern

A decorator adds behaviour to a service by wrapping it behind the same interface, so neither the service nor its callers change.

What makes it a decorator is that `CachingProductCatalogue` has two different relationships with the same interface:

- **IS-A:** it implements `IProductCatalogue`, so callers can use it in place of the real catalogue.
- **HAS-A:** it contains an `IProductCatalogue`, so it can pass the call on to the catalogue it wraps.

```mermaid
classDiagram
    direction TB

    class IProductCatalogue {
        <<interface>>
        +GetPrice(string sku) decimal
    }
    class CachingProductCatalogue {
        -IProductCatalogue inner
        +GetPrice(string sku) decimal
    }

    IProductCatalogue <|.. CachingProductCatalogue : implements (IS-A)
    CachingProductCatalogue o--> IProductCatalogue : wraps (HAS-A)
```

## What the demo shows

Shows `CachingProductCatalogue` wrapped around a product catalogue in `AddCatalogue`: the same product priced three times reaches the source once, and neither the catalogue nor its callers change. Two examples:

- [`in-memory/`](in-memory/): the cache lives inside the decorator, so everything is a singleton. Run: `dotnet test --project demos/04-decorator/in-memory/Decorator.Tests` · [Proof test](in-memory/Decorator.Tests/ProofTests.cs)
- [`ef-core/`](ef-core/): catalogue and decorator are scoped like the `DbContext`, the `IMemoryCache` is a singleton. SQLite in-memory, no container. Run: `dotnet test --project demos/04-decorator/ef-core/DecoratorEfCore.Tests` · [Proof test](ef-core/DecoratorEfCore.Tests/ProofTests.cs)

[Pattern note](../../docs/patterns/04-decorator.md) · [Guide row](../../PATTERN-GUIDE.md#configuration--wiring)

## Diagrams

All five show the [`ef-core/`](ef-core/) example. The caller is any controller or endpoint; in this demo the proof tests play that part, with one scope per request.

### Sequence: without the decorator

Every request goes to the database, though the price never changes: three requests, three queries.

```mermaid
sequenceDiagram
    autonumber
    participant Caller as Controller / Endpoint
    participant Catalogue as EfProductCatalogue
    participant Db as CatalogueDbContext
    participant Sql as Database

    loop Each of 3 requests (a new scope every time)
        Caller->>+Catalogue: GetPrice("SKU-001")
        Catalogue->>+Db: Products.Where(...).Select(...).SingleAsync()
        Db->>+Sql: SELECT Price
        Sql-->>-Db: 12.50
        Db-->>-Catalogue: 12.50
        Catalogue-->>-Caller: 12.50
    end
```

### Sequence: with the decorator

The **decorator** is `CachingProductCatalogue`, in the blue box. It stands between the caller and the real catalogue and implements the same `IProductCatalogue` interface, so neither of them changes:

- **To the caller** it looks like the catalogue: step 1 is the same call as in the diagram above.
- **What it adds** is the caching, before and after the real call: steps 2-3 and step 10.
- **What it leaves alone** is finding the price: on a miss it passes the same call on to the catalogue it wraps (step 4). On a hit it answers by itself.

The orange part is request 1, a cache miss. The green part is requests 2 and 3, both cache hits: three requests, one query.

```mermaid
sequenceDiagram
    autonumber
    participant Caller as Controller / Endpoint
    box rgba(37, 99, 235, 0.15) The decorator
        participant Decorator as CachingProductCatalogue
    end
    participant Cache as IMemoryCache
    participant Catalogue as EfProductCatalogue<br/>(wrapped, unchanged)
    participant Db as CatalogueDbContext
    participant Sql as Database

    rect rgba(234, 88, 12, 0.12)
        Caller->>+Decorator: GetPrice("SKU-001")
        Decorator->>+Cache: look up the price (added)
        Cache-->>-Decorator: miss
        Decorator->>+Catalogue: GetPrice("SKU-001") (passed on)
        Catalogue->>+Db: Products.Where(...).Select(...).SingleAsync()
        Db->>+Sql: SELECT Price
        Sql-->>-Db: 12.50
        Db-->>-Catalogue: 12.50
        Catalogue-->>-Decorator: 12.50
        Decorator->>Cache: store 12.50 for 5 minutes (added)
        Decorator-->>-Caller: 12.50
    end

    rect rgba(22, 163, 74, 0.12)
        loop Requests 2 and 3 (new scopes, same cache)
            Caller->>+Decorator: GetPrice("SKU-001")
            Decorator->>+Cache: look up the price (added)
            Cache-->>-Decorator: 12.50
            Decorator-->>-Caller: 12.50
        end
    end
```

### Components at runtime

Two requests inside the running app. Each scope gets its own decorator, catalogue and `DbContext`; the one `IMemoryCache` outlives them, so request 2 finds the price that request 1 stored.

```mermaid
flowchart TB
    subgraph app["Running application"]
        subgraph scope1["Request 1 (scope): cache miss"]
            db1["«component»<br/>CatalogueDbContext"]
            cat1["«component»<br/>EfProductCatalogue"]
            dec1["«component»<br/>CachingProductCatalogue"]
        end
        subgraph root["Application lifetime (singleton)"]
            cache["«component»<br/>IMemoryCache"]
        end
        subgraph scope2["Request 2 (scope): cache hit"]
            dec2["«component»<br/>CachingProductCatalogue"]
            cat2["«component»<br/>EfProductCatalogue"]
            db2["«component»<br/>CatalogueDbContext"]
        end
    end
    sql[("Database")]

    dec1 -->|"2. miss: IProductCatalogue"| cat1
    cat1 --> db1
    db1 -->|"3. SELECT"| sql
    dec1 -->|"1. look up, 4. store"| cache
    dec2 -->|"look up: hit"| cache
    dec2 -.->|"not called"| cat2
    cat2 -.-> db2

    classDef decorator fill:#dbeafe,stroke:#2563eb,color:#111827
    classDef singleton fill:#dcfce7,stroke:#16a34a,color:#111827
    classDef scoped fill:#ffedd5,stroke:#ea580c,color:#111827
    classDef idle fill:#f3f4f6,stroke:#9ca3af,color:#4b5563,stroke-dasharray:4 3
    classDef external fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    class dec1,dec2 decorator
    class cache singleton
    class cat1,db1 scoped
    class cat2,db2 idle
    class sql external
```

### Architecture

Who calls whom at runtime, and the lifetime of each part.

```mermaid
flowchart TB
    caller("Controller / Endpoint")
    decorator("<b>CachingProductCatalogue</b><br/>Scoped")
    cache("<b>IMemoryCache</b><br/>Singleton")
    catalogue("<b>EfProductCatalogue</b><br/>Scoped")
    db("<b>CatalogueDbContext</b><br/>Scoped")
    sql[("SQLite<br/>(in-memory)")]

    caller -->|"IProductCatalogue"| decorator
    decorator -->|"Check / Store"| cache
    decorator -->|"Cache miss"| catalogue
    catalogue --> db
    db --> sql

    classDef external fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    classDef decorator fill:#dbeafe,stroke:#2563eb,color:#111827
    classDef singleton fill:#dcfce7,stroke:#16a34a,color:#111827
    classDef scoped fill:#ffedd5,stroke:#ea580c,color:#111827
    class caller,sql external
    class decorator decorator
    class cache singleton
    class catalogue,db scoped
```

### Classes

`CachingProductCatalogue` both implements `IProductCatalogue` and wraps one: that pair of arrows is the decorator pattern. It has no arrow to `EfProductCatalogue`: the code knows only the interface, and the registration connects the two.

```mermaid
classDiagram
    direction TB

    class IProductCatalogue {
        <<interface>>
        +GetPrice(sku, ct) Task~decimal~
    }
    class CachingProductCatalogue {
        -IProductCatalogue inner
        -IMemoryCache cache
        +GetPrice(sku, ct) Task~decimal~
    }
    class EfProductCatalogue {
        -CatalogueDbContext db
        +GetPrice(sku, ct) Task~decimal~
    }
    class IMemoryCache {
        <<interface>>
    }
    class CatalogueDbContext {
        +DbSet~Product~ Products
    }
    class Product {
        +string Sku
        +decimal Price
    }

    IProductCatalogue <|.. CachingProductCatalogue : implements
    IProductCatalogue <|.. EfProductCatalogue : implements
    CachingProductCatalogue o--> IProductCatalogue : wraps (inner)
    CachingProductCatalogue --> IMemoryCache : caches in
    EfProductCatalogue --> CatalogueDbContext : queries
    CatalogueDbContext --> "*" Product : Products
```
