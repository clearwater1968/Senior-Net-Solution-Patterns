# Interview cheat sheet

All 20 patterns, for the last ten minutes before an interview. Each name links to the pattern's note, which has the detail.

## A. Composition and configuration

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [DI & lifetimes (#1)](patterns/01-dependency-injection.md) | DI sets lifetimes; none outlives what it holds | Requests share a `DbContext` | Lifetimes spread | In a singleton: open a scope |
| [Options (#2)](patterns/02-options.md) | Typed settings, validated at startup | Customer finds bad config | Bad setting stops the app | Same in every environment |
| [Strategy (#3)](patterns/03-strategy.md) | One class per rule variant, picked at runtime | New customer type mispriced | More types to navigate | Few, stable variants |
| [Decorator (#4)](patterns/04-decorator.md) | Wrap a service, same interface, to add caching | Caching mixed into pricing | Lifetime must suit the cache | Every handler needs it (#7) |
| [Adapter (#5)](patterns/05-adapter.md) | Our own interface, one class per vendor | Vendor types in checkout | A class per vendor | Only our own implementation |

## B. Application flow and structure

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [CQRS (#6)](patterns/06-cqrs.md) | Commands use entities; queries project to DTOs | List loads unused columns | Two shapes per concept | CRUD shows whole entity |
| [Mediator + pipeline (#7)](patterns/07-mediator-pipeline.md) | One dispatcher runs the same steps every time | A handler forgot to validate | Handlers harder to find | Small app, few endpoints |
| [Result (#8)](patterns/08-result.md) | Return a value or a typed error, don't throw | Out of stock returns a 500 | Every caller must check | Truly exceptional failures |
| [Vertical slices (#9)](patterns/09-vertical-slices.md) | One folder per feature, no links between them | One feature breaks another | Duplication on purpose | Small CRUD app |
| [Global error handling (#10)](patterns/10-global-error-handling.md) | One handler turns crashes into `ProblemDetails` | Empty 500, no log to match | Vague body, detail in log | Expected failures (#8) |

## C. Domain and data

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [Aggregate & value objects (#11)](patterns/11-aggregate-value-objects.md) | Values and root refuse any invalid change | Confirmed order changed | More types and mapping | CRUD screens |
| [Domain events (#12)](patterns/12-domain-events.md) | In-process handlers share one unit of work | Order saved without stock | Side effects are indirect | For another service (#19) |
| [Repository vs DbContext (#13)](patterns/13-repository-vs-dbcontext.md) | Load whole aggregates in one place, if it pays | Forgotten `Include` | Two interfaces, one class | Simple slices and CRUD |
| [Specification (#14)](patterns/14-specification.md) | A business rule written once, as an expression | List and count disagree | Must translate to SQL | Only one query uses it |
| [Optimistic concurrency (#15)](patterns/15-optimistic-concurrency.md) | Each save checks the version; the loser conflicts | Last item sold twice | Callers handle the 409 | Only one writer |

## D. Integration and reliability

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [Transactional outbox (#16)](patterns/16-outbox.md) | Save event with order; a relay publishes later | Crash loses the event | Duplicates; a relay to run | One database, one process |
| [Idempotency (#17)](patterns/17-idempotency.md) | Record message IDs and keys; repeats do nothing | A retry charges twice | A table that keeps growing | Naturally idempotent work |
| [Resilience (#18)](patterns/18-resilience.md) | Time out, retry, cut off what keeps failing | A blip fails the order | Retries can charge twice | No idempotency key (#17) |
| [Pub/Sub (#19)](patterns/19-pub-sub.md) | Publish to a broker, one queue per subscriber | Ordering calls every service | Duplicates, harder debugging | Caller needs an answer now |
| [Cache-aside (#20)](patterns/20-cache-aside.md) | Read cache first; writes remove the entry | Same query every request | Stale up to the TTL | Must never be stale |

**Before these:** the seven junior patterns, in the [prerequisites note](patterns/00-prerequisites.md).

**After these:** the [architect level](../dotnet-senior-patterns.md#architect-level-the-next-step), about trade-offs across systems and teams.
