using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace OptionsPattern.Tests.Naive;

// The obvious registration: bind the section and validate it, which looks complete.
// But options are built lazily, so the validation only runs the first time
// ShippingCalculator reads the value: on the first quote, not at startup.
public static class NaiveShippingRegistration
{
    public static IServiceCollection AddNaiveShipping(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ShippingOptions>()
            .Bind(configuration.GetSection(ShippingOptions.SectionName))
            .Validate(options => options.FreeShippingThreshold > 0, "Shipping:FreeShippingThreshold must be greater than 0.")
            .Validate(options => options.FlatRate >= 0, "Shipping:FlatRate must be 0 or more.");
        services.AddSingleton<ShippingCalculator>();
        return services;
    }
}
