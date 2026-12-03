using Microsoft.Extensions.DependencyInjection;

namespace Strategy;

public static class PricingRegistration
{
    public static IServiceCollection AddPricing(this IServiceCollection services)
    {
        // Singleton: the calculator holds no per-request state, only the fixed set of rules.
        services.AddSingleton<PriceCalculator>();
        return services;
    }
}
