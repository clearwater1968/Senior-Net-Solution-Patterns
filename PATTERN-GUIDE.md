# Pattern guide: start from the problem

New to design patterns? Start with the seven junior patterns in the [prerequisites note](docs/patterns/00-prerequisites.md).

Find what you're seeing, then follow the link. Each pattern has a **note** (rehearse it), a **demo** (the code) and a **proof** (the test that shows it matters).

**Sections:** [Configuration & wiring](#configuration--wiring) · [Request flow & errors](#request-flow--errors) · [Business rules & data](#business-rules--data) · [Integration & reliability](#integration--reliability) · [Performance](#performance) · [When NOT to](#when-not-to)

<!--
Each pattern PR adds its own rows; M5 polishes the guide. Row shape:
| <symptom, in the reader's words> | <Pattern name> (#NN) | <main cost> | [note](docs/patterns/NN-name.md) · [demo](demos/NN-name/) · [proof](demos/NN-name/<Name>.Tests/ProofTests.cs) |
One pattern may appear under several symptoms; one symptom may list alternatives.
-->

## Configuration & wiring

| I notice that… | Consider | Main trade-off | Links |
|---|---|---|---|
| A request sees another request's data, or a `DbContext` throws "a second operation was started" under load | DI & lifetimes (#1): no scoped service inside a singleton | Lifetimes spread: a service that holds a scoped one must be scoped too | [note](docs/patterns/01-dependency-injection.md) · [demo](demos/01-dependency-injection/) · [proof](demos/01-dependency-injection/DependencyInjection.Tests/ProofTests.cs) |
| A background singleton or hosted service needs a `DbContext` | DI & lifetimes (#1): create a scope per unit of work with `IServiceScopeFactory` | One more line of plumbing per unit of work | [note](docs/patterns/01-dependency-injection.md#when-not-to-use-it) |
| A lifetime mistake only shows up in Production, never on my machine | DI & lifetimes (#1): `ValidateScopes` and `ValidateOnBuild` in a test | A little startup time where validation is on | [note](docs/patterns/01-dependency-injection.md) · [demo](demos/01-dependency-injection/) · [proof](demos/01-dependency-injection/DependencyInjection.Tests/ProofTests.cs) |
| A wrong or missing setting is only noticed when the first customer hits it, not when the app deploys | Options (#2): `.Validate(...)` plus `ValidateOnStart()` | One bad setting stops the whole app at startup, so deployments need a rollback on failed start | [note](docs/patterns/02-options.md) · [demo](demos/02-options/) · [proof](demos/02-options/OptionsPattern.Tests/ProofTests.cs) |
| A missing setting silently becomes `0` or `null` and the app runs with it | Options (#2): bind a typed options class and validate each required value | A rule per value to write and keep in step with the settings | [note](docs/patterns/02-options.md#the-problem) |
| A setting changes but the running app keeps the old value | Options (#2): `IOptionsMonitor<T>` or `IOptionsSnapshot<T>` instead of `IOptions<T>` | Code must cope with values changing while it runs | [note](docs/patterns/02-options.md#trade-offs) |
| The same slow lookup runs again and again, and I want caching around the service without touching it | Decorator (#4): a caching class behind the same interface, wrapped around the service in the registration | One more class and a factory registration; the cache lives as long as the decorator | [note](docs/patterns/04-decorator.md) · [demo](demos/04-decorator/) · [proof](demos/04-decorator/Decorator.Tests/ProofTests.cs) |
| I need logging, metrics or retries around one service, but the class keeps growing with code that isn't its job | Decorator (#4): one decorator per concern, each wrapping the next | Stacked decorators are harder to debug, and their order changes behaviour | [note](docs/patterns/04-decorator.md#trade-offs) |

## Request flow & errors

| I notice that… | Consider | Main trade-off | Links |
|---|---|---|---|
| My API answers a crash with an empty 500, so the client has nothing to report but the time | Global error handling (#10): one `IExceptionHandler` plus `AddProblemDetails()`, so every crash returns the same problem+json body | One place decides every crash response, and the body is vague on purpose: the detail lives only in the log | [note](docs/patterns/10-global-error-handling.md) · [demo](demos/10-global-error-handling/) · [proof](demos/10-global-error-handling/GlobalErrorHandling.Tests/ProofTests.cs) |
| A customer reports an error, and I can't tell which entry in the logs is theirs | Global error handling (#10): the request's trace ID as the correlation ID in the problem body, matching the caller's `traceparent` and the log scope | The ID is only as useful as the log search behind it; a header echo is extra work if clients need it on success too | [note](docs/patterns/10-global-error-handling.md) · [demo](demos/10-global-error-handling/) · [proof](demos/10-global-error-handling/GlobalErrorHandling.Tests/ProofTests.cs) |
| My API answers 500 when an order is simply out of stock, so the client cannot tell an empty shelf from a crash | Result (#8): return a typed `Error` and map its kind to a `ProblemDetails` status (409 here) in one place at the edge | Every caller must check the result; C# does not force it | [note](docs/patterns/08-result.md) · [demo](demos/08-result/) · [proof](demos/08-result/ResultPattern.Tests/ProofTests.cs) |
| My handlers throw exceptions for ordinary business rules, and nothing in their signature says they can fail | Result (#8): return `Result<T>`, keep exceptions for the truly unexpected | More code at each call site than a `throw`, and one more shared type | [note](docs/patterns/08-result.md) · [demo](demos/08-result/) · [proof](demos/08-result/ResultPattern.Tests/ProofTests.cs) |
| One of my handlers lets invalid input through, because each handler validates for itself and one forgot | Mediator + pipeline (#7): one validation step, registered once as an open generic, runs before every handler | One more hop: the call goes through a dispatcher, so the handler is harder to find and step through | [note](docs/patterns/07-mediator-pipeline.md) · [demo](demos/07-mediator-pipeline/) · [proof](demos/07-mediator-pipeline/MediatorPipeline.Tests/ProofTests.cs) |
| My handlers all start and end with the same logging lines, copied by hand, and the copies drift | Mediator + pipeline (#7): a logging step around every handler, outermost so it also sees validation failures | Step order is behaviour: registered in the wrong order, logging misses the failures | [note](docs/patterns/07-mediator-pipeline.md) · [demo](demos/07-mediator-pipeline/) · [proof](demos/07-mediator-pipeline/MediatorPipeline.Tests/ProofTests.cs) |
| My code is organised by layer, so one small feature change touches controllers, services and repositories | Vertical slices (#9): one folder per feature with its endpoint, request and handler | Look-alike code is repeated across slices on purpose, and cross-cutting concerns need a home outside them (#7, #10) | [note](docs/patterns/09-vertical-slices.md) · [demo](demos/09-vertical-slices/) · [proof](demos/09-vertical-slices/VerticalSlices.Tests/ProofTests.cs) |
| Changing how orders are placed breaks cancelling, because one feature reuses another feature's request or handler | Vertical slices (#9): slices never reference each other, shared code lives outside the features, and an architecture test enforces it | One more test and package, and the shared folder must not grow back into a service layer | [note](docs/patterns/09-vertical-slices.md) · [demo](demos/09-vertical-slices/) · [proof](demos/09-vertical-slices/VerticalSlices.Tests/ProofTests.cs) |

## Business rules & data

| I notice that… | Consider | Main trade-off | Links |
|---|---|---|---|
| An `if`/`switch` on customer type keeps growing, and every new type means editing code that already works | Strategy (#3): one class per rule behind one interface, all registered in DI | More types to navigate: the rule set is no longer on one screen | [note](docs/patterns/03-strategy.md) · [demo](demos/03-strategy/) · [proof](demos/03-strategy/Strategy.Tests/ProofTests.cs) |
| A new customer type gets the wrong price with no error, because it fell through to a `default` branch | Strategy (#3): look the rule up by type and fail loudly when none is registered | An unknown type now throws, so every type needs a rule before it goes live | [note](docs/patterns/03-strategy.md#the-problem) |
| My orders end up with a quantity of 0 or −1, because each endpoint checks the `int` itself and one forgot | Aggregate & value objects (#11): a `Quantity` value object that refuses invalid values in its constructor | One more type per primitive, and each needs mapping at the JSON and database edges | [note](docs/patterns/11-aggregate-value-objects.md) · [demo](demos/11-aggregate-value-objects/) · [proof](demos/11-aggregate-value-objects/AggregateValueObjects.Tests/ProofTests.cs) |
| My confirmed orders still get new lines, because any code can add to the order's public list | Aggregate & value objects (#11): an `Order` aggregate root that owns its lines and refuses changes once confirmed | Every change goes through a method, and a refused change is an exception that the application service turns into a `Result` | [note](docs/patterns/11-aggregate-value-objects.md) · [demo](demos/11-aggregate-value-objects/) · [proof](demos/11-aggregate-value-objects/AggregateValueObjects.Tests/ProofTests.cs) |
| My order is saved but its stock was never reserved, because the stock reservation failed after the order was already saved | Domain events (#12): the order raises `OrderPlaced`, and its handler reserves stock inside the same `SaveChangesAsync`, before the base save | One save now spans two aggregates, so it holds locks on both, and the reservation no longer shows at the call site | [note](docs/patterns/12-domain-events.md) · [demo](demos/12-domain-events/) · [proof](demos/12-domain-events/DomainEvents.Tests/ProofTests.cs) |
| My place-order code grows a line for every side effect (stock, loyalty points, emails), and it has to know them all | Domain events (#12): the order records what happened, and each in-process side effect is its own handler registered in DI | Indirection: you find the side effects by searching for handlers of the event; work for other services belongs in integration events (#19) | [note](docs/patterns/12-domain-events.md) · [demo](demos/12-domain-events/) · [proof](demos/12-domain-events/DomainEvents.Tests/ProofTests.cs) |
| My handler rejects a valid order as empty, because its query forgot `Include(o => o.Lines)` | Repository vs DbContext (#13): one repository per aggregate root, whose `GetAsync` always loads the whole aggregate | Two interfaces and a class more than querying `DbContext` directly, and the repository still needs a database test | [note](docs/patterns/13-repository-vs-dbcontext.md) · [demo](demos/13-repository-vs-dbcontext/) · [proof](demos/13-repository-vs-dbcontext/RepositoryVsDbContext.Tests/ProofTests.cs) |
| My repository gains a method for every screen, and simple reads go through it for no reason | Repository vs DbContext (#13): `DbContext` is already a unit of work; query it directly for simple slices and reads, keep repositories for aggregates you change | Each handler writes its own query, so it must load what it needs itself | [note](docs/patterns/13-repository-vs-dbcontext.md) · [demo](demos/13-repository-vs-dbcontext/) · [proof](demos/13-repository-vs-dbcontext/RepositoryVsDbContext.Tests/ProofTests.cs) |
| My catalogue page lists 2 products under a heading that says 3, because the listing and the count each wrote their own copy of the filter | Specification (#14): write the rule once as a specification and have every query take it from there | One more type per rule, and the rule must stay something EF Core can translate to SQL | [note](docs/patterns/14-specification.md) · [demo](demos/14-specification/) · [proof](demos/14-specification/SpecificationPattern.Tests/ProofTests.cs) |
| My business rule is a `Where` lambda buried in a query, so I can only test it by running the whole query | Specification (#14): the rule as an `Expression` with `IsSatisfiedBy`, tested on single objects with no database | A one-query filter gains a class it may not need: extract it when a second query wants the rule | [note](docs/patterns/14-specification.md) · [demo](demos/14-specification/) · [proof](demos/14-specification/SpecificationPattern.Tests/ProofTests.cs) |

## Integration & reliability

| I notice that… | Consider | Main trade-off | Links |
|---|---|---|---|
| Vendor SDK types (request classes, status strings, amounts in cents) are spread through our business code | Adapter (#5): our own interface, shaped by the domain, with one adapter class per vendor | One more interface and a class per vendor, and the translation (units, rounding) needs care | [note](docs/patterns/05-adapter.md) · [demo](demos/05-adapter/) · [proof](demos/05-adapter/Adapter.Tests/ProofTests.cs) |
| Switching payment provider would mean rewriting checkout, not just changing configuration | Adapter (#5): business code depends on `IPaymentGateway`; DI picks the vendor's adapter | The interface must fit every vendor, so it cannot use any one vendor's shape | [note](docs/patterns/05-adapter.md) · [demo](demos/05-adapter/) · [proof](demos/05-adapter/Adapter.Tests/ProofTests.cs) |

## Performance

| I notice that… | Consider | Main trade-off | Links |
|---|---|---|---|

## When NOT to

| Temptation | Why it hurts | Do this instead |
|---|---|---|
| A mediator and pipeline in a small app with a few endpoints | Every call goes through a dispatcher for steps the app doesn't need yet, and "go to definition" no longer finds the handler | Let the endpoint call the handler and validate there; add a pipeline when several handlers share the same steps ([note](docs/patterns/07-mediator-pipeline.md#when-not-to-use-it)) |
| A generic `IRepository<T>` and `UnitOfWork` wrapped around `DbContext` | It copies `DbSet<T>` with fewer features, lets callers load order lines without their order, and can't know what each aggregate must `Include` | Use `DbContext` directly; add one repository per aggregate root where loading the whole aggregate in one place pays off ([note](docs/patterns/13-repository-vs-dbcontext.md#trade-offs)) |

<!-- Rows are added by the pattern PR that meets the trap; M5 completes the four traps listed in PLANNING-BRIEF.md section 4. -->
