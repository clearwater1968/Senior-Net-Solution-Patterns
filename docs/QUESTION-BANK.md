# Question bank

Answer each question aloud, then follow its link to check yourself against the model answer in the pattern note.
Questions keep their number from the note. If a number is missing here, that question is listed under another pattern, after "also in".

## Configuration & wiring

### DI & lifetimes (#1)

- **1.** [What is a captive dependency?](patterns/01-dependency-injection.md#interview-questions)
- **2.** [How do you find one?](patterns/01-dependency-injection.md#interview-questions)
- **3.** [How does a background service use a `DbContext`?](patterns/01-dependency-injection.md#interview-questions)
- **4.** [When do you choose transient over scoped?](patterns/01-dependency-injection.md#interview-questions)
- **5.** [What are keyed services?](patterns/01-dependency-injection.md#interview-questions)

### Options (#2)

- **1.** [`IOptions<T>` vs `IOptionsSnapshot<T>` vs `IOptionsMonitor<T>`?](patterns/02-options.md#interview-questions)
- **2.** [When does options validation run?](patterns/02-options.md#interview-questions)
- **3.** [What happens if a key is missing and nothing validates it?](patterns/02-options.md#interview-questions)
- **4.** [How do you validate options?](patterns/02-options.md#interview-questions)

### Decorator (#4)

- **1.** [Decorator vs inheritance?](patterns/04-decorator.md#interview-questions)
- **2.** [How do you register a decorator in Microsoft's container?](patterns/04-decorator.md#interview-questions)
- **3.** [Your caching decorator wraps a service that uses a `DbContext`. Which lifetimes?](patterns/04-decorator.md#interview-questions)
- **4.** [Where does .NET use the pattern itself?](patterns/04-decorator.md#interview-questions)
- **5.** [Decorator vs proxy vs adapter?](patterns/04-decorator.md#interview-questions) · also in Adapter, question 2: [Adapter vs decorator?](patterns/05-adapter.md#interview-questions)

## Request flow & errors

### Global error handling (#10)

- **1.** [Why not try/catch in every endpoint?](patterns/10-global-error-handling.md#interview-questions)
- **2.** [How is this a chain of responsibility?](patterns/10-global-error-handling.md#interview-questions)
- **3.** [You added an `IExceptionHandler` and errors vanished from the logs. Why?](patterns/10-global-error-handling.md#interview-questions)
- **4.** [What goes in a 500 response?](patterns/10-global-error-handling.md#interview-questions)
- **5.** [Trace ID or `X-Correlation-ID`?](patterns/10-global-error-handling.md#interview-questions)

### Result (#8)

- **1.** [When do you throw and when do you return a Result?](patterns/08-result.md#interview-questions)
- **2.** [Why not throw and map the exception to 409 in a global handler?](patterns/08-result.md#interview-questions)
- **3.** [What decides the status code?](patterns/08-result.md#interview-questions)
- **4.** [ErrorOr, FluentResults or Ardalis.Result?](patterns/08-result.md#interview-questions)

### Mediator + pipeline (#7)

- **1.** [Mediator pipeline vs ASP.NET Core middleware?](patterns/07-mediator-pipeline.md#interview-questions)
- **2.** [Pipeline step vs decorator?](patterns/07-mediator-pipeline.md#interview-questions)
- **3.** [Why return a failure instead of throwing a `ValidationException`?](patterns/07-mediator-pipeline.md#interview-questions)
- **4.** [Would you still use MediatR?](patterns/07-mediator-pipeline.md#interview-questions)

### Vertical slices (#9)

- **1.** [Vertical slices vs Clean Architecture?](patterns/09-vertical-slices.md#interview-questions)
- **2.** [Isn't the duplication between slices a smell?](patterns/09-vertical-slices.md#interview-questions)
- **3.** [How do you stop slices depending on each other?](patterns/09-vertical-slices.md#interview-questions)
- **4.** [Where do validation and logging go?](patterns/09-vertical-slices.md#interview-questions)

## Business rules & data

### Strategy (#3)

- **1.** [Strategy vs Template Method?](patterns/03-strategy.md#interview-questions)
- **2.** [How do you pick a strategy at runtime in .NET?](patterns/03-strategy.md#interview-questions)
- **3.** [How does Strategy relate to the Open/Closed Principle?](patterns/03-strategy.md#interview-questions)
- **4.** [What happens when no strategy matches?](patterns/03-strategy.md#interview-questions)

### Aggregate & value objects (#11)

- **1.** [What is an aggregate?](patterns/11-aggregate-value-objects.md#interview-questions)
- **2.** [Value object or entity?](patterns/11-aggregate-value-objects.md#interview-questions)
- **3.** [Why not validate in the controller?](patterns/11-aggregate-value-objects.md#interview-questions)
- **4.** [Throw or return a Result from the domain?](patterns/11-aggregate-value-objects.md#interview-questions)
- **5.** [How big should an aggregate be?](patterns/11-aggregate-value-objects.md#interview-questions)

### Domain events (#12)

- **1.** [Domain event or integration event?](patterns/12-domain-events.md#interview-questions) · also in Pub/Sub, question 1: [Domain event or integration event?](patterns/19-pub-sub.md#interview-questions)
- **2.** [Dispatch before or after `SaveChanges`?](patterns/12-domain-events.md#interview-questions)
- **3.** [Why does the aggregate record events instead of calling handlers?](patterns/12-domain-events.md#interview-questions)
- **4.** [Why clear the events before dispatching?](patterns/12-domain-events.md#interview-questions)

### Repository vs DbContext (#13)

- **1.** [Isn't `DbContext` already a repository and unit of work?](patterns/13-repository-vs-dbcontext.md#interview-questions)
- **2.** [Why not a generic `IRepository<T>`?](patterns/13-repository-vs-dbcontext.md#interview-questions)
- **3.** [How do you test each version?](patterns/13-repository-vs-dbcontext.md#interview-questions)
- **4.** [Where do queries go if you use repositories?](patterns/13-repository-vs-dbcontext.md#interview-questions)

### Specification (#14)

- **1.** [Why an `Expression<Func<T, bool>>` and not a `Func<T, bool>`?](patterns/14-specification.md#interview-questions)
- **2.** [How do you test a specification?](patterns/14-specification.md#interview-questions)
- **3.** [How would you combine two specifications?](patterns/14-specification.md#interview-questions)
- **4.** [Specification or repository method like `GetAvailableProducts()`?](patterns/14-specification.md#interview-questions)

### Optimistic concurrency (#15)

- **1.** [What is a lost update?](patterns/15-optimistic-concurrency.md#interview-questions)
- **2.** [How does EF Core detect the conflict?](patterns/15-optimistic-concurrency.md#interview-questions)
- **3.** [Optimistic or pessimistic?](patterns/15-optimistic-concurrency.md#interview-questions)
- **4.** [Why `xmin` on Postgres?](patterns/15-optimistic-concurrency.md#interview-questions)
- **5.** [What do you return to the client?](patterns/15-optimistic-concurrency.md#interview-questions)

### State machine (#22)

- **1.** [How do you stop a shipped order from being cancelled?](patterns/22-state-machine.md#interview-questions)
- **2.** [Why is that better than an `if` in `Cancel()`?](patterns/22-state-machine.md#interview-questions)
- **3.** [When would you use the GoF State pattern instead?](patterns/22-state-machine.md#interview-questions)
- **4.** [The table allows both moves and two users act at once. What happens?](patterns/22-state-machine.md#interview-questions)
- **5.** [What should the API return for a refused move?](patterns/22-state-machine.md#interview-questions)

## Integration & reliability

### Adapter (#5)

- **1.** [Adapter vs facade?](patterns/05-adapter.md#interview-questions)
- **3.** [Who owns the interface?](patterns/05-adapter.md#interview-questions)
- **4.** [How do you test code that charges a card?](patterns/05-adapter.md#interview-questions)

### Resilience (#18)

- **1.** [Which failures should you retry?](patterns/18-resilience.md#interview-questions)
- **2.** [Why backoff with jitter?](patterns/18-resilience.md#interview-questions)
- **3.** [What does a circuit breaker add to retry?](patterns/18-resilience.md#interview-questions)
- **4.** [Why are there two timeouts in the standard handler?](patterns/18-resilience.md#interview-questions)
- **5.** [`Microsoft.Extensions.Http.Polly` or `Http.Resilience`?](patterns/18-resilience.md#interview-questions)

### Pub/Sub (#19)

- **2.** [Why a queue per subscriber, not one shared queue?](patterns/19-pub-sub.md#interview-questions)
- **4.** [Can a published event be lost?](patterns/19-pub-sub.md#interview-questions)
- **5.** [Fanout or topic exchange?](patterns/19-pub-sub.md#interview-questions)

### Idempotency (#17)

- **1.** [Why must a consumer be idempotent?](patterns/17-idempotency.md#interview-questions) · also in Pub/Sub, question 3: [What does "at-least-once" mean for your handler?](patterns/19-pub-sub.md#interview-questions)
- **2.** [Why not check "processed?" before handling?](patterns/17-idempotency.md#interview-questions)
- **3.** [What does the server store for an idempotency key?](patterns/17-idempotency.md#interview-questions)
- **4.** [A retry arrives while the first request is still running?](patterns/17-idempotency.md#interview-questions)
- **5.** [What if the charge fails?](patterns/17-idempotency.md#interview-questions)

### Transactional outbox (#16)

- **1.** [What is the dual-write problem?](patterns/16-outbox.md#interview-questions)
- **2.** [Why not publish inside the database transaction, before commit?](patterns/16-outbox.md#interview-questions)
- **3.** [Does the outbox give exactly-once delivery?](patterns/16-outbox.md#interview-questions)
- **4.** [How do you run more than one relay?](patterns/16-outbox.md#interview-questions)
- **5.** [Polling relay or CDC?](patterns/16-outbox.md#interview-questions)

### Dead-letter queue (#21)

- **1.** [What is a poison message?](patterns/21-dead-letter-queue.md#interview-questions)
- **2.** [`basic.reject` or `basic.nack`?](patterns/21-dead-letter-queue.md#interview-questions)
- **3.** [What do you do with a message in the dead-letter queue?](patterns/21-dead-letter-queue.md#interview-questions)
- **4.** [Retry or dead-letter?](patterns/21-dead-letter-queue.md#interview-questions)
- **5.** [A quorum queue has no dead-letter queue. What happens to a poison message?](patterns/21-dead-letter-queue.md#interview-questions)

### Background queue (#23)

- **1.** [What is wrong with `_ = Task.Run(...)` in a request?](patterns/23-background-queue.md#interview-questions)
- **2.** [Why does your worker ignore `stoppingToken`?](patterns/23-background-queue.md#interview-questions)
- **3.** [What happens to the queue in a crash?](patterns/23-background-queue.md#interview-questions)
- **4.** [Why a bounded queue?](patterns/23-background-queue.md#interview-questions)
- **5.** [What happens when `ExecuteAsync` throws?](patterns/23-background-queue.md#interview-questions)

## Performance

### CQRS (#6)

- **1.** [Does CQRS need two databases?](patterns/06-cqrs.md#interview-questions)
- **2.** [Why `AsNoTracking` on a read?](patterns/06-cqrs.md#interview-questions)
- **3.** [What does a projection buy over loading entities and mapping?](patterns/06-cqrs.md#interview-questions)
- **4.** [How do you check what SQL a query runs?](patterns/06-cqrs.md#interview-questions)
- **5.** [Is CQRS the same as a mediator?](patterns/06-cqrs.md#interview-questions)

### Cache-aside (#20)

- **1.** [What is cache-aside?](patterns/20-cache-aside.md#interview-questions)
- **2.** [Remove or update the entry on a write?](patterns/20-cache-aside.md#interview-questions)
- **3.** [What is a cache stampede and how does `HybridCache` help?](patterns/20-cache-aside.md#interview-questions)
- **4.** [How do you pick a TTL?](patterns/20-cache-aside.md#interview-questions)
- **5.** [`IMemoryCache`, `IDistributedCache` or `HybridCache`?](patterns/20-cache-aside.md#interview-questions)
