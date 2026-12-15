using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly.CircuitBreaker;
using Resilience.Tests.Naive;
using Xunit;

namespace Resilience.Tests;

public class ProofTests
{
    private static readonly Uri PaymentApi = new("https://payments.orderflow.test/");

    [Fact]
    public async Task Without_resilience_a_transient_failure_fails_the_order()
    {
        // One 503, then the API is healthy again: a blip, not an outage.
        var paymentApi = new FakePaymentApi(HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable);
        var checkout = new NaiveCheckoutService(new HttpClient(paymentApi) { BaseAddress = PaymentApi });

        await Assert.ThrowsAsync<HttpRequestException>(() => checkout.Checkout(Guid.NewGuid(), 49.99m));

        // Nobody tried again: one call, and the order failed on a fault that was already gone.
        Assert.Equal(1, paymentApi.Calls);
    }

    [Fact]
    public async Task With_resilience_a_transient_failure_is_retried_and_the_order_succeeds()
    {
        // Two 503s, then the API recovers.
        var paymentApi = new FakePaymentApi(HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable);
        using var provider = BuildProvider(paymentApi, options =>
        {
            // Production waits about 2 s, then 4 s, between attempts; the test keeps the retries and drops the wait.
            options.Retry.Delay = TimeSpan.Zero;
        });
        var checkout = new CheckoutService(provider.GetRequiredService<PaymentApiClient>());

        await checkout.Checkout(Guid.NewGuid(), 49.99m);

        // The handler tried three times, and every attempt carried the payment's one Idempotency-Key.
        Assert.Equal(3, paymentApi.Calls);
        Assert.NotNull(paymentApi.IdempotencyKeys[0]);
        Assert.Single(paymentApi.IdempotencyKeys.Distinct());
    }

    [Fact]
    public async Task With_resilience_sustained_failure_opens_the_circuit_and_fails_fast()
    {
        // The API is down: every call answers 500.
        var paymentApi = new FakePaymentApi(HttpStatusCode.InternalServerError);
        using var provider = BuildProvider(paymentApi, options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            // Production needs 100 calls in 30 s before it judges the failure ratio; the test needs 2.
            options.CircuitBreaker.MinimumThroughput = 2;
        });
        var checkout = new CheckoutService(provider.GetRequiredService<PaymentApiClient>());

        // The first order's two failed attempts open the circuit; its third attempt is refused,
        // and retry does not retry a refusal.
        await Assert.ThrowsAsync<BrokenCircuitException>(() => checkout.Checkout(Guid.NewGuid(), 49.99m));
        var callsWhenTheCircuitOpened = paymentApi.Calls;

        // The next order fails at once, without another call to the API that is already struggling.
        await Assert.ThrowsAsync<BrokenCircuitException>(() => checkout.Checkout(Guid.NewGuid(), 19.99m));
        Assert.Equal(2, callsWhenTheCircuitOpened);
        Assert.Equal(callsWhenTheCircuitOpened, paymentApi.Calls);
    }

    private static ServiceProvider BuildProvider(FakePaymentApi paymentApi, Action<HttpStandardResilienceOptions> configure)
    {
        var services = new ServiceCollection();
        services.AddPaymentApiClient(configure)
            // The fake is the innermost handler, so the resilience handler sits in front of it.
            .ConfigurePrimaryHttpMessageHandler(() => paymentApi);
        return services.BuildServiceProvider();
    }
}
