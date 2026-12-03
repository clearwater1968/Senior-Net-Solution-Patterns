# 07 · Mediator + pipeline

**Category:** Application flow and structure · **Demo:** [`demos/07-mediator-pipeline/`](../../demos/07-mediator-pipeline/) · **Guide:** [Request flow & errors](../../PATTERN-GUIDE.md#request-flow--errors)

## In one sentence
Every request goes through one dispatcher that runs the same pipeline steps (validation, logging, later transactions) around its handler, so cross-cutting code is written once and no handler can forget it.

## The problem
Ordering has a `PlaceOrder` handler that checks the customer and quantity, then logs the outcome. The next developer writes `CancelOrder` by copying it: the two log lines come along, the validation doesn't. Nothing fails to compile and nothing looks wrong. The first anyone hears of it is a cancellation recorded for order `""`. Every new handler is another copy, and every change to the logging format is an edit in every handler.

## How it looks in .NET
- `IRequestHandler<TRequest, TValue>` holds only the business step and returns a `Result<TValue>`. `IPipelineStep<TRequest, TValue>` gets the request and a `next` delegate, and can act before, after or instead of it.
- `Dispatcher.Send<TRequest, TValue>` resolves the handler and every step from DI and nests them. The caller names both types, so there is no `IRequest<T>` marker and no reflection.
- `LoggingStep` logs the type name and outcome on the way out; `ValidationStep` runs every FluentValidation `IValidator<TRequest>` and returns a `Validation` failure instead of calling `next`.
- In the demo: the `// PATTERN:` lines are the two open-generic registrations in `OrderingRegistration.AddOrdering`. Handlers and validators get one explicit line each.

```csharp
// PATTERN: registered once, closed by DI for every request type.
services.AddScoped(typeof(IPipelineStep<,>), typeof(LoggingStep<,>));
services.AddScoped(typeof(IPipelineStep<,>), typeof(ValidationStep<,>));

// In Dispatcher.Send: the first registered step ends up outermost.
Func<Task<Result<TValue>>> next = () => handler.Handle(request, ct);
foreach (var step in steps.Reverse())
{
    var inner = next;
    next = () => step.Handle(request, inner, ct);
}
return next();
```

## Trade-offs
- Indirection: "Go to definition" on `Send` lands in the dispatcher, not the handler. Debugging means stepping through every step.
- Order is behaviour. Logging registered after validation never sees a validation failure; a transaction step must wrap the handler but not the logging. The proof test fails if the two lines are swapped.
- Explicit generic arguments (`Send<PlaceOrder, string>`) are verbose but keep the dispatcher free of reflection. An `IRequest<TValue>` marker shortens the call at the cost of a reflection or source-generator lookup.
- Validation failures come back as `Result` errors here, a single joined message. A real API usually wants a per-field dictionary (`ValidationResult.ToDictionary()`) for `ProblemDetails`.

## When NOT to use it
- A small app with a handful of endpoints: let the endpoint call the handler, and validate at the endpoint. ASP.NET Core 11's [`AddValidation()`](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11?view=aspnetcore-11.0) validates Minimal API arguments with no mediator at all.
- One concern around one service: that is a decorator (#4), with no dispatcher.
- Concerns about HTTP (auth, CORS, exception handling) belong in ASP.NET Core [middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/) (#10), which already runs around every HTTP request.

## Junior vs senior vs architect view
- **Junior:** puts validation and logging at the top of each handler, and copies them into the next one.
- **Senior:** writes each concern once as a pipeline step, registers it as an open generic, and knows the order the steps run in.
- **Architect:** decides which concerns run in the pipeline and which in middleware, and whether a hand-rolled dispatcher or a library (MediatR, commercially licensed since v13; Wolverine) is worth owning.

## Interview questions
1. **Mediator pipeline vs ASP.NET Core middleware?** Middleware sees HTTP requests; the pipeline sees typed application requests, so it also runs for messages and background jobs, and a step can use the request's type (its validators).
2. **Pipeline step vs decorator?** The same idea: a step is a decorator registered once as an open generic, so it wraps every handler instead of one service.
3. **Why return a failure instead of throwing a `ValidationException`?** An invalid request is expected, not exceptional. A `Result` keeps it in the type signature and avoids exceptions as control flow (#8).
4. **Would you still use MediatR?** It is now commercially licensed, and the core is about 30 lines: a dispatcher, two interfaces and a loop. Many teams hand-roll it, as here; MediatR adds notifications and streaming.

## Proof in this repo
`ProofTests.Without_pipeline_forgotten_validation_lets_invalid_cancel_through` runs `NaiveCancelOrderHandler`, copied from `NaivePlaceOrderHandler` without its validation: an empty order ID succeeds, is recorded as cancelled, and the copied log line says `ok`. `ProofTests.With_pipeline_every_handler_is_validated_and_logged` sends an invalid `PlaceOrder` and an invalid `CancelOrder` through the dispatcher: both return a `Validation` failure, the store stays empty, and `FakeLogger` holds one entry per request type (`PlaceOrder: validation`, `CancelOrder: validation`), which shows logging runs outside validation. Neither handler has a line of validation or logging.

## Learn more
- [Refactoring.Guru: Mediator](https://refactoring.guru/design-patterns/mediator)
- [CQRS without MediatR (dev.to)](https://dev.to/adrianbailador/cqrs-without-mediatr-hand-rolled-command-and-query-handlers-in-net-amm)
- [MediatR licensing summary](https://dariusz-wozniak.github.io/fossed/library/mediatr)
- [MS Docs: Dependency injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [MS Docs: `FakeLogger` API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.logging.testing.fakelogger)
- [FluentValidation: dependency injection](https://docs.fluentvalidation.net/en/latest/di.html)
