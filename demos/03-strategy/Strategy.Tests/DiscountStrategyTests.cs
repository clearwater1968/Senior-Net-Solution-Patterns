using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Strategy.Tests;

// One test per strategy that AddPricing ships with: each rule is small enough to check on its own.
public class DiscountStrategyTests
{
    [Fact]
    public void Regular_customer_pays_full_price()
    {
        Assert.Equal(100m, CreateCalculator().Price("Regular", 100m));
    }

    [Fact]
    public void Gold_customer_gets_10_percent_off()
    {
        Assert.Equal(90m, CreateCalculator().Price("Gold", 100m));
    }

    private static PriceCalculator CreateCalculator() =>
        new ServiceCollection()
            .AddPricing()
            .BuildServiceProvider()
            .GetRequiredService<PriceCalculator>();
}
