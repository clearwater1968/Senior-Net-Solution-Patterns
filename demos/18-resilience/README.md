# 18 · Resilience

Shows checkout paying through a fake Payment API that fails on cue. Over a plain `HttpClient` one 503 fails the order; through `AddStandardResilienceHandler` two 503s are retried with the same `Idempotency-Key` and the order succeeds, and when every call fails the circuit opens and the next payment fails fast without reaching the API.

Run: `dotnet test --project demos/18-resilience/Resilience.Tests`

[Pattern note](../../docs/patterns/18-resilience.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](Resilience.Tests/ProofTests.cs)
