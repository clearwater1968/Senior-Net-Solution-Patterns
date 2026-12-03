namespace Strategy.Tests;

// The new customer type, written outside the demo's main project on purpose:
// it shows that adding a rule needs no change to the code that already prices orders.
public class WholesaleDiscount : IDiscountStrategy
{
    public string CustomerType => "Wholesale";

    public decimal Apply(decimal subtotal) => subtotal * 0.80m;
}
