# 08 · Result

**Category:** Application flow and structure · **Demo:** [`demos/08-result/`](../../demos/08-result/) · **Guide:** [Request flow & errors](../../PATTERN-GUIDE.md#request-flow--errors)

## In one sentence
An operation that can fail in a known way returns a `Result<T>` holding either the value or a typed `Error`, and the edge maps that error to the right HTTP status, so expected failures never travel as exceptions.

## The problem
A customer orders 3 keyboards and only 2 are in stock. The obvious handler throws `OutOfStockException`. Nothing catches it on purpose, so it reaches the framework's exception handler, which can only say "something broke": a 500 with the generic RFC 9110 `type`. The client cannot tell an empty shelf from a crash, and the method signature never said the order could fail. Throwing is also slow next to a plain return, which is why ASP.NET Core's guidance is not to use exceptions for normal flow ([Learn: Minimize exceptions](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/best-practices?view=aspnetcore-11.0#minimize-exceptions)).

## How it looks in .NET
- `Result<T>` (`IsSuccess`, `Value`, `Error`, `Success(value)`, `Failure(error)`) and `Error(Code, Message, Kind)` with `ErrorKind { Validation, NotFound, Conflict }`, about 35 lines in `Result.cs`. No library.
- `PlaceOrderHandler.Handle` returns `Result<PlacedOrder>`; out of stock is `ErrorKind.Conflict` with code `out-of-stock`.
- `ErrorProblemMapping.ToProblem` is one `switch` from kind to status, returned with `TypedResults.Problem`. The endpoint returns `Results<Ok<PlacedOrder>, ProblemHttpResult>`, so its signature lists both outcomes ([Learn: TypedResults](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-11.0#returning-multiple-result-types-with-typedresults)).
- `AddProblemDetails()` + `UseExceptionHandler()` with no custom handler, so a Result error and a real crash share one body shape ([Learn: Handle errors in APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-11.0)), the same as #10.
- The `// PATTERN:` lines are the out-of-stock return in `PlaceOrder.cs`, the `switch` in `ErrorProblemMapping.cs` and the endpoint's check in `Program.cs`.

```csharp
var statusCode = error.Kind switch
{
    ErrorKind.Validation => StatusCodes.Status400BadRequest,
    ErrorKind.NotFound => StatusCodes.Status404NotFound,
    ErrorKind.Conflict => StatusCodes.Status409Conflict,
    _ => throw new UnreachableException($"No status code for {error.Kind}."),
};
return TypedResults.Problem(title: error.Message, statusCode: statusCode,
    type: $"https://orderflow.example/errors/{error.Code}");

// The endpoint: Results<Ok<PlacedOrder>, ProblemHttpResult>
return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
```

## Trade-offs
- Every caller must check `IsSuccess`, and a chain of calls that can each fail gets noisy. Libraries hide this with `Map`/`Bind`; the demo leaves them out to keep the shape plain.
- C# has no built-in union or exhaustive check of results, so the discipline is by convention: nothing stops a caller from ignoring `Error`.
- A result type is one more concept to share across a codebase, and mixing two (yours and a library's) is worse than either.

## When NOT to use it
- The failure is truly exceptional (database down, bug, broken invariant): throw, and let #10's global handler turn it into a 500.
- Simple CRUD where the only failure is "not found": a nullable return and `TypedResults.NotFound()` say the same with less ceremony.

## Junior vs senior vs architect view
- **Junior:** throws a custom exception for every business rule and catches it in the controller, or lets it become a 500.
- **Senior:** returns a typed error for expected failures, maps it to `ProblemDetails` in one place at the edge, and keeps exceptions for the unexpected.
- **Architect:** agrees one error contract (codes, `type` URIs, problem shape) across services, so clients can act on `out-of-stock` without parsing messages.

## Interview questions
1. **When do you throw and when do you return a Result?** Return a Result for outcomes the caller is expected to handle (validation, not found, business rules); throw for what nobody can handle locally (infrastructure failure, bugs).
2. **Why not throw and map the exception to 409 in a global handler?** It works, but the failure is hidden from the signature, costs a throw per request, and the handler must know every business exception. The Result keeps the mapping explicit and cheap.
3. **What decides the status code?** The error's kind, in one mapping at the edge. The handler knows nothing about HTTP, so it can be reused from a message consumer.
4. **ErrorOr, FluentResults or Ardalis.Result?** They add `Map`/`Bind`, implicit conversions and, in some, ready-made ASP.NET Core mapping. Fine for a team that wants them; hand-rolled is about 35 lines and has no dependency.

## Proof in this repo
`ProofTests.Without_result_out_of_stock_returns_500` starts the naive app (same endpoint, same `AddProblemDetails` + `UseExceptionHandler`) on a test server and orders 3 of the 2 keyboards in stock: the thrown `OutOfStockException` comes back as 500 with the generic RFC 9110 `type`. `ProofTests.With_result_out_of_stock_returns_409_problem_without_exception` sends the same order to the demo through `WebApplicationFactory<Program>`: it gets 409 with `type` `https://orderflow.example/errors/out-of-stock`, and `AppDomain.FirstChanceException` sees zero exceptions thrown from the demo's assembly during the request.

## Learn more
- [Milan Jovanović: Result pattern](https://milanjovanovic.tech/blog/functional-error-handling-in-dotnet-with-the-result-pattern)
- [Learn: Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-11.0)
- [Learn: ASP.NET Core best practices, Minimize exceptions](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/best-practices?view=aspnetcore-11.0#minimize-exceptions)
