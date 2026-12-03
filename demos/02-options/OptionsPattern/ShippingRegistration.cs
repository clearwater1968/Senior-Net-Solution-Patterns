using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace OptionsPattern;

public static class ShippingRegistration
{
    public static IServiceCollection AddShipping(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ShippingOptions>()
            .Bind(configuration.GetSection(ShippingOptions.SectionName))
            // Delegate validation keeps the rules next to the binding with no extra package.
            .Validate(options => options.FreeShippingThreshold > 0, "Shipping:FreeShippingThreshold must be greater than 0.")
            .Validate(options => options.FlatRate >= 0, "Shipping:FlatRate must be 0 or more.")
            // PATTERN: options are validated lazily, on first read. ValidateOnStart runs the checks when the host starts, so a bad setting fails the deployment, not the first customer's quote.
            .ValidateOnStart();
        services.AddSingleton<ShippingCalculator>();
        return services;
    }
}
