# 10 · Global error handling

Shows `POST /orders` crashing because the order store is down. One `IExceptionHandler` logs the crash and returns `ProblemDetails` whose `traceId` is the caller's own trace ID; the naive app returns an empty 500.

Run: `dotnet test --project demos/10-global-error-handling/GlobalErrorHandling.Tests`

[Pattern note](../../docs/patterns/10-global-error-handling.md) · [Guide row](../../PATTERN-GUIDE.md#request-flow--errors) · [Proof test](GlobalErrorHandling.Tests/ProofTests.cs)
