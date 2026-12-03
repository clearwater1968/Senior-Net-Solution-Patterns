namespace Strategy.Tests.Naive;

// The obvious first version: one switch with a case per customer type.
// Every new type means editing this method, and a type nobody added falls through
// to the default branch and quietly pays full price.
public class NaivePriceCalculator
{
    public decimal Price(string customerType, decimal subtotal) => customerType switch
    {
        "Regular" => subtotal,
        "Gold" => subtotal * 0.90m,
        _ => subtotal,
    };
}
