using Microsoft.Extensions.DependencyInjection;

namespace Strategy;

public static class PricingRegistration
{
    public static IServiceCollection AddPricing(this IServiceCollection services)
    {
        // Registered as the interface, so PriceCalculator receives them all as IEnumerable<IDiscountStrategy>.
        services.AddSingleton<IDiscountStrategy, RegularDiscount>();
        services.AddSingleton<IDiscountStrategy, GoldDiscount>();

        // Singleton: the calculator holds no per-request state, only the fixed set of rules.
        services.AddSingleton<PriceCalculator>();
        return services;
    }
}
