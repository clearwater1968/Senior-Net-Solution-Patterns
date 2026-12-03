using Strategy.Tests.Naive;
using Xunit;

namespace Strategy.Tests;

public class ProofTests
{
    [Fact]
    public void Without_strategy_new_customer_type_silently_pays_full_price()
    {
        var calculator = new NaivePriceCalculator();

        // Sales starts selling to Wholesale customers, but nobody added a case to the switch.
        var price = calculator.Price("Wholesale", 100m);

        // No error, no warning: the default branch charges full price instead of 20% off.
        // The only fix is to edit the switch, in code that already works for every other type.
        Assert.Equal(100m, price);
    }
}
