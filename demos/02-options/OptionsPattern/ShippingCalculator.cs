using Microsoft.Extensions.Options;

namespace OptionsPattern;

public sealed class ShippingCalculator(IOptions<ShippingOptions> options)
{
    public decimal Quote(decimal orderTotal)
    {
        // Reading .Value builds and validates the options the first time. Without ValidateOnStart,
        // this line is where a bad setting is first noticed: inside a customer's request.
        var shipping = options.Value;
        return orderTotal >= shipping.FreeShippingThreshold ? 0m : shipping.FlatRate;
    }
}
