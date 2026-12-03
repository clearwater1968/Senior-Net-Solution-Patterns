using Microsoft.Extensions.DependencyInjection;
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

    [Fact]
    public void With_strategy_new_customer_type_is_added_by_registering_one_class()
    {
        // The demo's registration stays as it is; Wholesale arrives as one new class and one line.
        using var provider = new ServiceCollection()
            .AddPricing()
            .AddSingleton<IDiscountStrategy, WholesaleDiscount>()
            .BuildServiceProvider();

        var calculator = provider.GetRequiredService<PriceCalculator>();

        // 20% off, with no edit to PriceCalculator, the other discounts or AddPricing.
        Assert.Equal(80m, calculator.Price("Wholesale", 100m));
    }
}
