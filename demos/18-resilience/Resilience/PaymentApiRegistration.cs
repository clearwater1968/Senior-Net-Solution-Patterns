using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace Resilience;

public static class PaymentApiRegistration
{
    // Production passes `_ => { }` and gets the defaults; tests pass test-sized options, so the settings show in the test.
    public static IHttpClientBuilder AddPaymentApiClient(
        this IServiceCollection services, Action<HttpStandardResilienceOptions> configure)
    {
        var builder = services.AddHttpClient<PaymentApiClient>(client =>
            client.BaseAddress = new Uri("https://payments.orderflow.test/"));
        // PATTERN: one call adds rate limiter, total timeout, retry, circuit breaker and attempt timeout,
        // outermost first, in front of every request this client sends.
        builder.AddStandardResilienceHandler(configure);
        return builder;
    }
}
