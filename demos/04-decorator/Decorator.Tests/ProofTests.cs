using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Decorator.Tests;

public class ProofTests
{
    [Fact]
    public void Without_decorator_repeated_lookups_hit_the_catalogue_every_time()
    {
        // The same registration with no decorator: the catalogue itself is the IProductCatalogue.
        var counting = new CountingProductCatalogue();
        using var provider = new ServiceCollection()
            .AddSingleton<IProductCatalogue>(counting)
            .BuildServiceProvider();

        var catalogue = provider.GetRequiredService<IProductCatalogue>();

        // Three order lines for the same product.
        catalogue.GetPrice("SKU-001");
        catalogue.GetPrice("SKU-001");
        catalogue.GetPrice("SKU-001");

        // Every lookup went to the slow source, though the price never changed.
        Assert.Equal(3, counting.Calls);
    }

    [Fact]
    public void With_decorator_repeated_lookups_call_the_inner_catalogue_once()
    {
        // The demo's own wiring, with the counting catalogue as the inner service in place of the in-memory one.
        using var provider = new ServiceCollection()
            .AddCatalogue<CountingProductCatalogue>()
            .BuildServiceProvider();

        // Three order lines for the same product, each resolving the catalogue as separate orders would.
        // The cache lives in the decorator, so this only stays at one call if every resolve gets the same decorator.
        var prices = new[]
        {
            provider.GetRequiredService<IProductCatalogue>().GetPrice("SKU-001"),
            provider.GetRequiredService<IProductCatalogue>().GetPrice("SKU-001"),
            provider.GetRequiredService<IProductCatalogue>().GetPrice("SKU-001"),
        };

        // One trip to the slow source, and the cached price is the one it returned.
        Assert.Equal(1, provider.GetRequiredService<CountingProductCatalogue>().Calls);
        Assert.All(prices, price => Assert.Equal(CountingProductCatalogue.Price, price));
    }
}
