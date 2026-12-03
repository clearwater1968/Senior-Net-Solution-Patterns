using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Strategy.Tests;

// One test per strategy that AddPricing ships with: each rule is small enough to check on its own.
public class DiscountStrategyTests
{
    [Fact]
    public void Regular_customer_pays_full_price()
    {
        using var provider = BuildProvider();

        Assert.Equal(100m, provider.GetRequiredService<PriceCalculator>().Price("Regular", 100m));
    }

    [Fact]
    public void Gold_customer_gets_10_percent_off()
    {
        using var provider = BuildProvider();

        Assert.Equal(90m, provider.GetRequiredService<PriceCalculator>().Price("Gold", 100m));
    }

    private static ServiceProvider BuildProvider() =>
        new ServiceCollection()
            .AddPricing()
            .BuildServiceProvider();
}
