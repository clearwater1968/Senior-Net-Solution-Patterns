# Interview cheat sheet

All 23 patterns, for the last ten minutes before an interview. Each name links to the pattern's note, which has the detail.

## A. Composition and configuration

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [DI & lifetimes (#1)](patterns/01-dependency-injection.md) | Inject parts; never outlive what you hold | Shared `DbContext` | Holders go scoped | Scoped in singleton |
| [Options (#2)](patterns/02-options.md) | Typed settings, validated at startup | Config fails late | Bad value stops app | Same in every env |
| [Strategy (#3)](patterns/03-strategy.md) | One class per rule, picked at runtime | Mispriced new type | More types | Few, stable variants |
| [Decorator (#4)](patterns/04-decorator.md) | Same-interface wrapper adds behaviour | Caching in pricing | Cache lifetime | All handlers need it |
| [Adapter (#5)](patterns/05-adapter.md) | Own interface, one class per vendor | Vendor types leak | A class per vendor | Only our own code |

## B. Application flow and structure

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [CQRS (#6)](patterns/06-cqrs.md) | Writes use entities, reads use DTOs | Unused columns | Two shapes to keep | Whole-entity CRUD |
| [Mediator + pipeline (#7)](patterns/07-mediator-pipeline.md) | One dispatcher runs shared steps | Missed validation | Harder to navigate | Few endpoints |
| [Result (#8)](patterns/08-result.md) | Return a typed error, don't throw | Out of stock = 500 | Callers must check | Truly exceptional |
| [Vertical slices (#9)](patterns/09-vertical-slices.md) | One isolated folder per feature | One breaks another | Some duplication | Small CRUD app |
| [Global error handling (#10)](patterns/10-global-error-handling.md) | One handler: same 500 body, log, ID | Untraceable 500s | Vague error body | Expected failures |

## C. Domain and data

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [Aggregate & value objects (#11)](patterns/11-aggregate-value-objects.md) | Value objects and root guard rules | Invalid orders | Types, mapping | CRUD screens |
| [Domain events (#12)](patterns/12-domain-events.md) | Event handlers share the same save | Order without stock | Hidden effects | For other services |
| [Repository vs DbContext (#13)](patterns/13-repository-vs-dbcontext.md) | Load whole aggregates in one place | Forgotten `Include` | Extra layer | Simple CRUD |
| [Specification (#14)](patterns/14-specification.md) | One business rule as one expression | Rule copies drift | Must fit SQL | One query only |
| [Optimistic concurrency (#15)](patterns/15-optimistic-concurrency.md) | Save checks version; the loser fails | Last item oversold | 409s to handle | Only one writer |
| [State machine (#22)](patterns/22-state-machine.md) | One table lists every allowed move | Cancel after ship | General `Apply` | One simple rule |

## D. Integration and reliability

| Pattern | In one line | Fixes | Costs | Not when |
|---|---|---|---|---|
| [Transactional outbox (#16)](patterns/16-outbox.md) | Save event in same transaction; relay | Crash loses event | Duplicates, lag | One DB and process |
| [Idempotency (#17)](patterns/17-idempotency.md) | Store IDs and keys; repeats are safe | Retry charges twice | Growing table | Already idempotent |
| [Resilience (#18)](patterns/18-resilience.md) | Time out, retry, then break the circuit | Blip fails an order | Duplicate calls | Keyless POST retry |
| [Pub/Sub (#19)](patterns/19-pub-sub.md) | Publish once, one queue per subscriber | Ordering calls all | Harder to debug | Answer needed now |
| [Cache-aside (#20)](patterns/20-cache-aside.md) | Read cache first, remove entry on write | Repeated queries | Stale until TTL | Never-stale data |
| [Dead-letter queue (#21)](patterns/21-dead-letter-queue.md) | Move a message aside after N failures | Bad message blocks | Queue to watch | Strict sequence |
| [Background queue (#23)](patterns/23-background-queue.md) | Hosted worker drains a bounded queue | Restart loses email | Lost in a crash | Must never be lost |

**Before these:** the seven junior patterns, in the [prerequisites note](patterns/00-prerequisites.md).

**After these:** the [architect level](../dotnet-senior-patterns.md#architect-level-the-next-step), about trade-offs across systems and teams.
