# 18 · Resilience (retry, circuit breaker, timeout)

**Category:** Integration and reliability · **Demo:** [`demos/18-resilience/`](../../demos/18-resilience/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
Every outbound call gets a timeout, transient failures are retried with backoff, and a dependency that keeps failing is cut off by a circuit breaker, so a blip doesn't fail an order and an outage doesn't drag our service down with it.

## The problem
Checkout pays for an order by POSTing to the external Payment API. Most days that works; a few times an hour the API answers 503 for a second while it scales or redeploys. Over a plain `HttpClient` each blip is a failed order, though trying again a moment later would have worked. When the API is truly down it gets worse: every checkout waits for its own failure, threads pile up behind a dependency that cannot answer, and our retries add load to a service that is already struggling.

## How it looks in .NET
- `Microsoft.Extensions.Http.Resilience` (Polly v8): `AddHttpClient<PaymentApiClient>().AddStandardResilienceHandler(configure)` puts five strategies in front of every request, outermost first: rate limiter; total timeout 30 s; retry 3 times with exponential backoff from 2 s and jitter; circuit breaker (failure ratio 0.1, minimum throughput 100, sampling 30 s, break 5 s); attempt timeout 10 s ([Learn: HTTP resilience](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)).
- Retry handles 5xx, 408, 429, `HttpRequestException` and `TimeoutRejectedException`, on every HTTP method, POST included, unless you call `options.Retry.DisableForUnsafeHttpMethods()` ([Learn](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)). So a retried payment must be safe to repeat: the API must be idempotent (#17).
- An open circuit throws `BrokenCircuitException` (`Polly.CircuitBreaker`) without sending the request, and retry does not retry it: the circuit test shows both.
- In the demo: `PaymentApiRegistration.AddPaymentApiClient` in [`demos/18-resilience/Resilience/`](../../demos/18-resilience/Resilience/). The `// PATTERN:` lines are the `AddStandardResilienceHandler` call and the `Idempotency-Key` header in `PaymentApiClient`. `CheckoutService` catches nothing.

```csharp
var builder = services.AddHttpClient<PaymentApiClient>(client =>
    client.BaseAddress = new Uri("https://payments.orderflow.test/"));
builder.AddStandardResilienceHandler(configure); // production: _ => { }

// In PaymentApiClient.Pay: one key per payment, carried by every retry.
request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
```

## Trade-offs
- **Retries duplicate non-idempotent calls.** A 503 can arrive after the API charged the card. Without an idempotency key, the retry charges again. Either the API deduplicates by key (#17) or you call `DisableForUnsafeHttpMethods()` and accept that POSTs fail on the first blip.
- **The defaults are tuned for real traffic, not tests.** A minimum throughput of 100 calls means the circuit never opens in a test, and a 2 s delay makes each retry test wait. The tests set `Retry.Delay = TimeSpan.Zero` and `CircuitBreaker.MinimumThroughput = 2`, visibly, in the test. Production passes the defaults.
- **Timeouts end with `TimeoutRejectedException`** (`Polly.Timeout`), not `System.TimeoutException`, so `catch` blocks and logs must expect it. After the 5 s break the circuit goes **half-open**: one trial call decides whether it closes again or stays open. Testing those needs time you control: `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing` ([Learn: HTTP resilience](https://learn.microsoft.com/dotnet/core/resilience/http-resilience), [Polly: circuit breaker](https://www.pollydocs.org/strategies/circuit-breaker.html)). This demo does not test them.
- **One more layer to reason about.** The circuit is shared by every call through the client, so one failing endpoint can open it for the healthy ones; `SelectPipelineByAuthority()` gives each host its own pipeline if that matters ([Learn](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)).

## When NOT to use it
- An operation that is not idempotent and has no idempotency key: retrying it is the bug. Disable retries for unsafe methods, or fix the API first (#17).
- Calls inside your own process, or to a database whose driver already retries (EF Core's `EnableRetryOnFailure`, [Learn: connection resiliency](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency)): a second retry layer multiplies attempts.
- A user waiting on a page for something that can wait: put the work on a queue (#19) instead of retrying in the request.

## Junior vs senior vs architect view
- **Junior:** wraps the call in a `for` loop with `Thread.Sleep`, or hand-wires `Microsoft.Extensions.Http.Polly`, which is deprecated ([Learn](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)). The handler is a decorator around the HTTP call (#4).
- **Senior:** adds the standard handler to every outbound client, knows its defaults and what it retries, and pairs retried POSTs with idempotency keys.
- **Architect:** sets the time budget across the call chain (our total timeout must fit inside our caller's), decides which dependencies may fail fast and what the user sees then, and watches circuit state in telemetry.

## Interview questions
1. **Which failures should you retry?** Transient ones: 5xx, 408, 429, network errors and timeouts. Not 400 or 404: the same request fails the same way. And only operations that are safe to repeat.
2. **Why backoff with jitter?** Backoff gives the dependency time to recover; jitter spreads the retries of many clients so they don't all hit it in the same instant.
3. **What does a circuit breaker add to retry?** Retry helps one call through a blip. The breaker sees that many calls are failing and stops sending any for a while, so we fail fast and the dependency gets room to recover.
4. **Why are there two timeouts in the standard handler?** The attempt timeout (10 s) bounds one try; the total timeout (30 s) bounds the whole call, retries and backoff included.
5. **`Microsoft.Extensions.Http.Polly` or `Http.Resilience`?** `Http.Resilience`: it is built on Polly v8, and the older package is deprecated.

## Proof in this repo
`ProofTests.Without_resilience_a_transient_failure_fails_the_order` sends one payment through `NaiveCheckoutService` over a plain `HttpClient`: one 503 throws `HttpRequestException` after one call. `ProofTests.With_resilience_a_transient_failure_is_retried_and_the_order_succeeds` scripts `503, 503, 200` behind `AddPaymentApiClient`: the order succeeds, and `FakePaymentApi` saw 3 calls with one `Idempotency-Key`. `ProofTests.With_resilience_sustained_failure_opens_the_circuit_and_fails_fast` answers only 500 with a minimum throughput of 2: the first order's third attempt and the next order both throw `BrokenCircuitException`, and the API's call count stays at 2. Both `With_` tests fail if the `AddStandardResilienceHandler` line is removed.

## Learn more
- [MS Docs: HTTP resilience](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)
- [Azure Architecture Center: Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry)
- [Azure Architecture Center: Circuit Breaker pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/circuit-breaker)
- [Polly documentation](https://www.pollydocs.org)
