# The 23 Most Important Senior C# / .NET Business-Solution Patterns

*Learning index · compiled 2026-12-01 · scope: line-of-business APIs, back offices, e-commerce, SaaS*

## How the three levels differ

| Level | The question they answer | Scope | What "knowing a pattern" means |
|---|---|---|---|
| **Junior** | "How do I implement this?" | A class or a feature | Recognises the pattern, implements it when told, follows the project's existing structure |
| **Senior** | "Should we use this *here*, and what does it cost?" | One application or service | Chooses, combines and removes patterns; owns failure modes (duplicates, retries, concurrency); can justify *not* using a pattern |
| **Architect** | "What must stay true across teams, services and years?" | Many services, teams and data stores | Chooses architecture styles, consistency models and migration paths; documents trade-offs |

The same pattern can sit at every level. A junior uses a repository. A senior decides whether EF Core's `DbContext` already is one. An architect decides where persistence boundaries fall between services.

## How the list was chosen

No official ranking exists, so this is a consensus built by hand. A pattern made the senior list when it showed up repeatedly across:
1. **Microsoft guidance**: the .NET microservices e-book and eShop reference apps, the Azure Architecture Center, and the .NET docs.
2. **Senior roadmaps and interview guides**: codewithmukesh, milanm/DotNet-Developer-Roadmap, jopr.org and dev.to senior checklists.
3. **Recognised community teachers**: Milan Jovanović, Anton Martyniuk, Steve Smith (Ardalis), Jimmy Bogard and Chris Richardson.

Patterns marked **⚠ contested** have strong agreement that you must *know* them but open debate on *how much* to use them. Understanding that debate is part of the senior skill.

*Note (2026-12-31): patterns 21 to 23 were added later, to close gaps the first 20 demos left open ([ADR 0008](docs/adr/0008-three-more-patterns-after-the-first-20.md)). Each sits in the table of its category, so the numbers there are not in one sequence.*

---

## Senior level: the 23 patterns

### A. Composition and configuration

| # | Pattern | Description | When to use | Learn it here |
|---|---|---|---|---|
| 1 | **Dependency Injection & service lifetimes** | Classes receive their dependencies through constructors. The container manages Singleton, Scoped and Transient lifetimes. Keyed services were added in .NET 8. | Always in ASP.NET Core. The senior skill is lifetime correctness: no scoped `DbContext` inside a singleton (a captive dependency), plus knowing when keyed services or factories are needed. | [MS Docs: Dependency injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection) |
| 2 | **Options pattern** | Strongly typed config classes bound from `appsettings`, environment variables or Key Vault through `IOptions<T>`, `IOptionsSnapshot<T>` and `IOptionsMonitor<T>`, with validation at startup. | Any setting a class depends on. Use `ValidateOnStart()` so bad config fails the deployment instead of the first request. Choose Snapshot or Monitor when values must reload. | [MS Docs: Options pattern](https://learn.microsoft.com/dotnet/core/extensions/options) · [codewithmukesh: IOptions vs Snapshot vs Monitor](https://codewithmukesh.com/blog/options-pattern-in-aspnet-core/) |
| 3 | **Strategy** | A family of interchangeable algorithms behind one interface, chosen at runtime. | Business rules that vary by customer, country, product type or tenant, such as pricing, tax, shipping or payment provider. It replaces growing `switch`/`if` chains. | [Refactoring.Guru: Strategy](https://refactoring.guru/design-patterns/strategy) |
| 4 | **Decorator** | Wraps an implementation of the same interface to add behaviour without changing it. | Cross-cutting concerns around one service: caching, logging, metrics, retries. In .NET you meet it in `DelegatingHandler` for `HttpClient` and in Scrutor's `Decorate`. | [Refactoring.Guru: Decorator](https://refactoring.guru/design-patterns/decorator) |
| 5 | **Adapter / Facade over third parties** | Hide an external SDK or API (payment, email, ERP) behind your own interface, shaped by your domain. | Every external dependency you don't control. It keeps vendor types out of business code and makes switching providers or testing cheap. | [Refactoring.Guru: Adapter](https://refactoring.guru/design-patterns/adapter) · [Refactoring.Guru: Facade](https://refactoring.guru/design-patterns/facade) |

### B. Application flow and structure

| # | Pattern | Description | When to use | Learn it here |
|---|---|---|---|---|
| 6 | **CQRS (simple, single database)** | Separate command (write) and query (read) models. Writes go through the domain model. Reads use lean projections such as `AsNoTracking`, Dapper or SQL views. | Read and write shapes differ, or reads dominate. Senior-level CQRS uses **one database**. Separate read stores are an architect-level decision. | [Azure: CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) · [MS e-book: CQRS in eShopOnContainers](https://docs.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/eshoponcontainers-cqrs-ddd-microservice) |
| 7 | **Mediator + pipeline behaviours** ⚠ contested | One handler per request, dispatched through a mediator. Validation, logging and transactions run as pipeline behaviours around every handler. MediatR has been commercially licensed since v13 (July 2025), so many teams now write their own small dispatcher. | Many use cases that share cross-cutting steps. Skip it for small apps where an endpoint can call a handler directly. Learn the pattern, not just the library. | [Refactoring.Guru: Mediator](https://refactoring.guru/design-patterns/mediator) · [CQRS without MediatR (dev.to)](https://dev.to/adrianbailador/cqrs-without-mediatr-hand-rolled-command-and-query-handlers-in-net-amm) · [MediatR licensing summary](https://dariusz-wozniak.github.io/fossed/library/mediatr) |
| 8 | **Result pattern** | Return `Result<T>` with typed errors for *expected* failures (validation, not found, business-rule violations) instead of throwing exceptions. Map it to `ProblemDetails` at the edge. | Business operations that can fail in known ways. Keep exceptions for the truly exceptional. Libraries include ErrorOr, FluentResults and Ardalis.Result. | [Milan Jovanović: Result pattern](https://milanjovanovic.tech/blog/functional-error-handling-in-dotnet-with-the-result-pattern) |
| 9 | **Vertical Slice Architecture** ⚠ contested | Organise code by feature (endpoint + request + handler + validator in one folder) instead of by technical layer. "Minimise coupling between slices, maximise coupling within a slice." | Most new business APIs. Combine it with Clean Architecture boundaries only where a module has a rich domain. | [Jimmy Bogard: Vertical Slice Architecture](https://jimmybogard.com/vertical-slice-architecture/) · [Milan Jovanović: VSA vs Clean Architecture](https://milanjovanovic.tech/blog/vertical-slice-architecture) |
| 10 | **Middleware / Chain of Responsibility (global error handling)** | Each request passes through a chain of handlers. Centralise error handling with `IExceptionHandler` (.NET 8+) and `ProblemDetails`. | Concerns that apply to every request: errors, correlation IDs, auth, tenant resolution. Exception handling should live in one place, not in try/catch blocks in every controller. | [MS Docs: Handle errors in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) · [Refactoring.Guru: Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility) |

### C. Domain and data

| # | Pattern | Description | When to use | Learn it here |
|---|---|---|---|---|
| 11 | **Tactical DDD: Aggregates, Entities, Value Objects** | Business rules live in the model. An aggregate root guards invariants. Value objects (often C# `record`s) replace primitive obsession, for example `Money` and `Email`. | Domains with real rules: orders, billing, bookings, inventory. Don't use it for CRUD screens, where it only adds ceremony. | [MS e-book: DDD & CQRS patterns](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/) · [MS e-book: Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) |
| 12 | **Domain Events** | An aggregate records that something happened (`OrderPlaced`). Handlers react to it in-process, usually dispatched around `SaveChanges`. | Side effects that should not live inside the aggregate, such as sending email or updating another aggregate. Domain events stay in-process; integration events (#19) cross boundaries. | [MS e-book: Domain events](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) |
| 13 | **Repository + Unit of Work** ⚠ contested | A collection-like interface for loading and saving aggregates, with one transaction per unit of work. EF Core's `DbContext`/`DbSet` already implement both. | Use repositories for aggregate roots in a rich domain, or when you need to hide persistence. Use `DbContext` directly for simple slices and queries. Avoid generic `IRepository<T>` wrappers. | [MS e-book: Persistence layer design](https://learn.microsoft.com/en-us/dotnet/standard/microservices-architecture/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design) · [Milan Jovanović: Repository pattern (for)](https://milanjovanovic.tech/blog/repository-pattern-csharp) · [Gunnar Peipman: No need for repositories (against)](https://dev.to/gpeipman/no-need-for-repositories-and-unit-of-work-with-entity-framework-core-48mh) |
| 14 | **Specification** | Encapsulate a query rule (filter, includes, ordering, paging) as a reusable, testable object. | The same query logic is repeated across handlers, or you want named business queries without a bloated repository. | [Ardalis.Specification (GitHub)](https://github.com/ardalis/Specification) |
| 15 | **Optimistic concurrency** | A version column (`rowversion`/concurrency token) detects when two users edit the same record. The loser gets `DbUpdateConcurrencyException` and the API returns 409. | Any record more than one user or process can edit: stock levels, balances, approvals. It is the business-correctness bug most often missed below senior level. | [MS Docs: EF Core concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) |
| 22 | **State machine (order lifecycle)** | One table lists every allowed move from one status to the next, and the entity refuses any other. The status has a private setter, so nothing can skip the table. | Any record with a life cycle: orders, invoices, approvals, support tickets. It replaces status checks spread over methods, where one forgotten check lets a shipped order be cancelled. Use the GoF State pattern (a class per state) when behaviour differs per state, not only the allowed moves. | [Refactoring.Guru: State](https://refactoring.guru/design-patterns/state) · [Stateless (GitHub)](https://github.com/dotnet-state-machine/stateless) |

### D. Integration and reliability

| # | Pattern | Description | When to use | Learn it here |
|---|---|---|---|---|
| 16 | **Transactional Outbox** | Write the message to an outbox table in the *same* transaction as the business change. A background worker publishes it to the broker afterwards. | Any time you save data *and* publish an event or call another system. Without it, a crash between the two steps leaves the systems inconsistent. | [microservices.io: Transactional outbox](https://microservices.io/patterns/data/transactional-outbox) |
| 17 | **Idempotency (idempotent consumer / idempotency keys)** | Handling the same message or request twice gives the same result. Track processed message IDs, or accept an `Idempotency-Key` header on POST. | Every message consumer (brokers deliver at least once) and every payment or order-creating endpoint that clients might retry. Outbox (#16) requires it. | [microservices.io: Idempotent consumer](https://microservices.io/patterns/communication-style/idempotent-consumer.html) |
| 18 | **Retry + Circuit Breaker + Timeout (resilience)** | Retry transient faults with backoff, stop calling a failing dependency (circuit breaker), and bound every call with a timeout. In .NET: `Microsoft.Extensions.Http.Resilience` (Polly v8), via `AddStandardResilienceHandler()`. | Every outbound HTTP, database or broker call. Retrying non-idempotent operations is dangerous, so pair this with #17. `Microsoft.Extensions.Http.Polly` is deprecated. | [MS Docs: HTTP resilience](https://learn.microsoft.com/dotnet/core/resilience/http-resilience) · [Azure: Retry](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry) · [Azure: Circuit Breaker](https://learn.microsoft.com/en-us/azure/architecture/patterns/circuit-breaker) |
| 19 | **Publish/Subscribe with integration events** | Publishers emit events to a broker (Azure Service Bus, RabbitMQ). Subscribers react without the publisher knowing them. | Decouple modules or services when the caller doesn't need an immediate answer: notifications, downstream updates, reporting feeds. | [Azure: Publisher-Subscriber](https://learn.microsoft.com/en-us/azure/architecture/patterns/publisher-subscriber) · [MS e-book: Integration events](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/integration-event-based-microservice-communications) |
| 20 | **Cache-Aside** | Read from the cache, and on a miss load from the database and populate the cache. In .NET 9+, `HybridCache` combines in-memory and distributed caching and adds stampede protection. | Read-heavy, slow-changing data such as catalogues, reference data and permissions. The senior decisions are invalidation, TTLs and accepting staleness. | [Azure: Cache-Aside](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside) · [MS Docs: HybridCache](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid) |
| 21 | **Dead-letter queue and retry limit** | Count the failed attempts at a message and, after a limit, move it to a separate queue instead of trying it again. The messages behind it get through. | Every message consumer: sooner or later a message arrives that can never succeed. Someone must watch the dead-letter queue, fix the cause and replay. A replay delivers the message again, so pair this with #17. | [RabbitMQ: Dead letter exchanges](https://www.rabbitmq.com/docs/dlx) · [RabbitMQ: Poison message handling](https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling) · [Enterprise Integration Patterns: Dead Letter Channel](https://www.enterpriseintegrationpatterns.com/patterns/messaging/DeadLetterChannel.html) |
| 23 | **Background queue** | A request puts slow work on a bounded in-memory queue and returns. A hosted worker (`BackgroundService` reading a `Channel<T>`) does the work, and at shutdown the host waits for it to empty the queue, up to the shutdown timeout. | Slow work the caller doesn't wait for, such as a confirmation email. It replaces `_ = Task.Run(...)`, which the host doesn't know about. The queue lives in memory, so a crash loses it: work that must survive needs an outbox (#16) or a broker (#19). | [MS Docs: Hosted services](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services) · [MS Docs: Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) · [Azure: Queue-Based Load Leveling](https://learn.microsoft.com/en-us/azure/architecture/patterns/queue-based-load-leveling) |

---

## Junior level: the prerequisites

You should be comfortable with these before starting the senior list.

| Pattern | Description | When to use | Learn it here |
|---|---|---|---|
| **Layered (N-tier) architecture** | Controller → Service → Data access. Each layer talks only to the one below. | Small and medium apps; the default most codebases start from. | [MS Docs: Common web app architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) |
| **MVC** | Separates the model, the view and the controller handling the request. | ASP.NET Core MVC and Razor apps; the basis for Web API controllers. | [MS Docs: ASP.NET Core MVC overview](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview) |
| **Factory Method** | A method or class decides which concrete type to create. | Object creation depends on input or configuration. | [Refactoring.Guru: Factory Method](https://refactoring.guru/design-patterns/factory-method) |
| **Builder** | Builds a complex object step by step. | Complex objects and test data builders in unit tests. | [Refactoring.Guru: Builder](https://refactoring.guru/design-patterns/builder) |
| **Singleton (and why DI replaces it)** | One instance per application. | In .NET, register as a DI singleton instead of writing a static `Instance` property. | [Refactoring.Guru: Singleton](https://refactoring.guru/design-patterns/singleton) |
| **Observer (.NET events)** | Subscribers are notified when a subject changes. | UI events and in-process notifications; the basis for domain events. | [Refactoring.Guru: Observer](https://refactoring.guru/design-patterns/observer) |
| **Template Method** | A base class fixes the steps of an algorithm and subclasses fill them in. | Shared workflows with small variations; prefer composition (Strategy) as code grows. | [Refactoring.Guru: Template Method](https://refactoring.guru/design-patterns/template-method) |

---

## Architect level: the next step

Here the patterns are about **trade-offs across systems and teams**: consistency versus availability, team autonomy versus operational cost, and knowing when *not* to distribute.

| Pattern | Description | When to use | Learn it here |
|---|---|---|---|
| **Clean / Onion / Hexagonal architecture** | Dependencies point inward to the domain, and infrastructure plugs in through ports and adapters. | Long-lived systems with rich domains and several infrastructure adapters. Choosing it, or choosing VSA, is an architecture decision. | [ardalis/CleanArchitecture](https://github.com/ardalis/CleanArchitecture) · [On .NET Live: Clean Architecture, Vertical Slices & Modular Monoliths](https://learn.microsoft.com/en-us/shows/on-dotnet/on-dotnet-live-clean-architecture-vertical-slices-and-modular-monoliths-oh-my) |
| **Modular Monolith** | One deployable split into modules with enforced boundaries, a private data schema per module and contract-only communication. | The default starting point for most new business systems. It postpones microservices until a module needs separate scaling or ownership. | [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd) |
| **Microservices + Bounded Contexts** | Independently deployable services, each owning one bounded context. | Multiple teams that need independent release cycles. It brings real operational cost, and premature distribution is a common anti-pattern. | [MS e-book: .NET Microservices Architecture](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/) |
| **Database per Service** | Each service owns its data, and no other service reads its tables. | A prerequisite for truly independent services. It forces you to handle data consistency across services. | [microservices.io: Database per service](https://microservices.io/patterns/data/database-per-service.html) |
| **Saga (orchestration / choreography)** | A distributed transaction made of local steps, each with a compensating action instead of a rollback. | Business processes that span services, such as order → payment → shipping. | [microservices.io: Saga](https://microservices.io/patterns/data/saga.html) |
| **Event Sourcing** | Store state as an append-only log of events and derive the current state from it. | You need a full audit history, temporal queries or complex event-driven domains. It is costly, so avoid it as a default. | [Azure: Event Sourcing](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing) |
| **Strangler Fig** | Replace a legacy system piece by piece behind a routing façade. | Modernising legacy .NET Framework, WCF or monolith systems without a big-bang rewrite. | [Azure: Strangler Fig](https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig) |
| **Anti-Corruption Layer** | A translation layer that protects your model from a legacy or foreign system's model. | Integrating with ERPs, legacy systems or another team's context whose model you don't want leaking in. | [Azure: Anti-Corruption Layer](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) |
| **API Gateway / Backends for Frontends** | A single entry point, or one backend per client type, in front of the services. | Several clients (web, mobile, partners) with different needs. Handles routing, aggregation, auth and rate limiting at the edge. | [Azure: Backends for Frontends](https://learn.microsoft.com/en-us/azure/architecture/patterns/backends-for-frontends) · [Azure: Gateway Routing](https://learn.microsoft.com/en-us/azure/architecture/patterns/gateway-routing) |
| **Bulkhead** | Isolate resources (pools, queues, instances) so that one failure cannot take everything down. | Critical and non-critical workloads that share infrastructure. | [Azure: Bulkhead](https://learn.microsoft.com/en-us/azure/architecture/patterns/bulkhead) |
| **Throttling / Rate Limiting** | Cap consumption per tenant or client, and pace your own calls to throttled services. | Multi-tenant APIs, public APIs, and batch jobs that hit quota-limited services. | [Azure: Throttling](https://learn.microsoft.com/azure/architecture/patterns/throttling) · [Azure: Rate Limiting](https://learn.microsoft.com/azure/architecture/patterns/rate-limiting-pattern) |
| **Multi-tenancy models** | Choose between a shared database, a schema per tenant and a database per tenant, and decide how tenants are isolated. | SaaS products. It affects cost, security, compliance and every data-access decision. | [Azure: Architect multitenant solutions](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/overview) |

---

## Suggested learning order

1. **Composition first (1–5).** Everything else is wired through DI and options.
2. **Flow (6–10).** Build one feature as a vertical slice with a handler, Result, validation pipeline and global error handling.
3. **Domain and data (11–15, 22).** Give that feature a real aggregate, a domain event, concurrency protection and a table of allowed status moves.
4. **Reliability (16–21, 23).** Publish an integration event through an outbox, consume it idempotently, set aside a message that always fails, call an external API with resilience, cache a read, and move slow work to a background queue.
5. **Then the architect layer.** Split the app into a modular monolith before considering microservices.

## Background sources for the consensus

- [Microsoft: Tackle business complexity with DDD and CQRS](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/)
- [Azure Architecture Center: Cloud design patterns](https://learn.microsoft.com/azure/architecture/patterns)
- [jopr.org: Design patterns, junior / middle / senior interview answers](https://jopr.org/blog/detail/part5-design-patterns-csharp-interview-questions)
- [codewithmukesh: .NET Developer Roadmap 2026](https://codewithmukesh.com/blog/dotnet-developer-roadmap/)
- [Oliver Fries: Core knowledge every senior C#/.NET developer must master in 2026](https://dev.to/oliver_fries_dotnet_legacy_exp/the-core-knowledge-every-senior-cnet-developer-must-master-in-2026-5lm)
- [Milan Jovanović: MediatR and MassTransit going commercial](https://milanjovanovic.tech/blog/mediatr-and-masstransit-going-commercial-what-this-means-for-you)
- [nimblepros: Patterns used in eShopOnWeb](https://nimblepros.github.io/eShopOnWeb/explore/patterns)
