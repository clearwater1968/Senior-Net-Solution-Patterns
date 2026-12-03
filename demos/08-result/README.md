# 08 · Result

Shows `POST /orders` returning an out-of-stock order as a typed `Error` inside a `Result<T>`, mapped to a 409 `ProblemDetails` with its own `type`, with no exception thrown. The naive endpoint throws `OutOfStockException` and the client gets a generic 500.

Run: `dotnet test --project demos/08-result/ResultPattern.Tests`

[Pattern note](../../docs/patterns/08-result.md) · [Guide row](../../PATTERN-GUIDE.md#request-flow--errors) · [Proof test](ResultPattern.Tests/ProofTests.cs)
