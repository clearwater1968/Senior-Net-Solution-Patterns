# 10 · Global error handling

**Category:** Application flow and structure · **Demo:** [`demos/10-global-error-handling/`](../../demos/10-global-error-handling/) · **Guide:** [Request flow & errors](../../PATTERN-GUIDE.md#request-flow--errors)

## In one sentence
One exception handler at the front of the request pipeline turns every unexpected crash into the same `ProblemDetails` response, logs it, and hands the client a correlation ID that finds that log entry.

## The problem
A customer places an order and the order store is down. `POST /orders` throws, nothing catches it, and the server sends a `500` with an [empty body](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-11.0#server-exception-handling). The client can only say "it failed around 10:14". Support searches the logs by time and guesses which of a hundred errors was theirs. The usual fix, a try/catch in every endpoint, drifts: each one returns a slightly different body, and the endpoint someone forgot still sends the empty 500.

## How it looks in .NET
- `GlobalExceptionHandler : IExceptionHandler`, registered with `AddExceptionHandler<T>()` and run by `app.UseExceptionHandler()`. Handlers are a **chain of responsibility**: the middleware calls them [in registration order](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-11.0#iexceptionhandler) until one returns `true`.
- `AddProblemDetails()` registers `IProblemDetailsService`, which writes `application/problem+json` and adds a [`traceId`](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-11.0#produce-a-problemdetails-payload-for-exceptions): by default the full W3C id `00-<trace id>-<span id>-<flags>`.
- **Correlation ID = the request's trace ID.** ASP.NET Core continues the caller's [`traceparent`](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-concepts), and every log line of the request carries the same `TraceId` in its [logging scope](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/logging/?view=aspnetcore-11.0#specify-the-trace-context-for-logging-scopes). One `CustomizeProblemDetails` callback in `Program.cs` keeps only the bare 32-hex trace ID, which pastes straight into a log search.
- **The trap:** since .NET 10, when a handler returns `true` the middleware [no longer logs the exception](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-11.0#suppressdiagnosticscallback) (.NET 8 and 9 did). So the handler logs it itself, or the client gets a trace ID that leads to nothing.
- `// PATTERN:` lines: the log call and the `TryWriteAsync` call in `GlobalExceptionHandler.cs`, and the `traceId` line in `Program.cs`.

```csharp
public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
{
    // The middleware skips its own error log once a handler returns true.
    logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

    httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
    return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext });
}
```

## Trade-offs
- One place decides what a crash looks like, so it also decides for every endpoint. A handler that maps too many exception types to 4xx codes slowly becomes hidden control flow.
- The body is deliberately vague: no message, no stack trace. The detail lives in the log, so the log search has to work, and the trace ID is what makes it work.
- A header carrying the ID (`traceparent` or the older `X-Correlation-ID`) would show it on successful responses too. The demo keeps it in the error body only; a custom `X-Correlation-ID` is a second ID to generate, pass on and log, where the W3C trace ID already travels by itself.

## When NOT to use it
- For **expected** failures such as out of stock or validation: throwing and catching them globally hides business outcomes in exceptions. Return a typed error instead ([Result, #8](08-result.md)).
- As a substitute for handling an exception where you can actually recover (retry, fall back): catch it there; the global handler is for what nobody could handle.

## Junior vs senior vs architect view
- **Junior:** wraps each endpoint in try/catch and returns `ex.Message`, or lets the crash through.
- **Senior:** one `IExceptionHandler` plus `AddProblemDetails`, logs inside the handler, ties the response to the trace, and keeps the [developer exception page](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-11.0#developer-exception-page), which shows a stack trace, to Development only.
- **Architect:** makes the error contract (problem+json, the trace ID) the same across every service and gateway, so one trace ID follows a failure through the whole system.

## Interview questions
1. **Why not try/catch in every endpoint?** It repeats, drifts, and misses the endpoint someone forgot. Middleware sees every exception from everything after it in the pipeline, in one place.
2. **How is this a chain of responsibility?** Each `IExceptionHandler` either handles the exception (returns `true`) or passes it to the next one; the middleware's default is the end of the chain.
3. **You added an `IExceptionHandler` and errors vanished from the logs. Why?** Since .NET 10 a handled exception isn't logged by the middleware. Log in the handler, or set `SuppressDiagnosticsCallback = _ => false`.
4. **What goes in a 500 response?** A stable shape (problem+json), a status and a correlation ID; never the exception message or stack trace, which can leak internals.
5. **Trace ID or `X-Correlation-ID`?** The W3C trace ID is already created, propagated over HTTP and attached to logs; a custom header is the pre-W3C convention and needs its own plumbing.

## Proof in this repo
`ProofTests.Without_global_error_handling_crash_returns_empty_500_without_trace_id` runs the naive app (`Naive/NaiveOrderingApp.cs`, no handler, no problem details) on Kestrel, so the client sees what a real server sends: the order store throws, and the response is a `500` with an empty body. `ProofTests.With_global_error_handling_crash_returns_problem_details_with_callers_trace_id` runs the demo through `WebApplicationFactory<Program>` with the same throwing store, sends a `traceparent` with a known trace ID, and gets a `500` `application/problem+json` whose `traceId` is exactly that ID. Both run as Production. Neither test asserts on log content, so the handler's log call is shown, not proven. To prove it, register [`FakeLogger`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.logging.testing.fakelogger) from `Microsoft.Extensions.Diagnostics.Testing` in the test host (`AddFakeLogging()`) and assert that `GetFakeLogCollector().GetSnapshot()` holds an Error record carrying the thrown exception.

## Learn more
- [MS Docs: Handle errors in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling)
- [MS Docs: Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api)
- [Refactoring.Guru: Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility)
- [MS Docs: Distributed tracing concepts](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-concepts)
