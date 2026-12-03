namespace OptionsPattern;

// Bound from the "Shipping" configuration section. A plain class with settable
// properties, so the configuration binder can fill it; a missing key keeps the default (0).
public sealed class ShippingOptions
{
    public const string SectionName = "Shipping";

    // Orders at or above this total ship free. Must be greater than 0.
    public decimal FreeShippingThreshold { get; set; }

    // What every other order pays for shipping. Must be 0 or more.
    public decimal FlatRate { get; set; }
}
