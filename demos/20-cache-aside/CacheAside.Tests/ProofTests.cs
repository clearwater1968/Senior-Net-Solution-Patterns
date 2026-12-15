using CacheAside.Tests.Naive;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CacheAside.Tests;

public class ProofTests
{
    private static readonly Product Keyboard = new(1, "Keyboard", 49.99m);

    [Fact]
    public void Without_cache_aside_repeated_reads_hit_the_store_every_time()
    {
        var store = new ProductStore();
        store.Add(Keyboard);
        var catalogue = new NaiveCatalogue(store);

        // Three visitors open the same product page.
        catalogue.GetProduct(Keyboard.Id);
        catalogue.GetProduct(Keyboard.Id);
        catalogue.GetProduct(Keyboard.Id);

        // Every read went to the database, though the product never changed.
        Assert.Equal(3, store.Reads);
    }

    [Fact]
    public async Task With_cache_aside_repeated_reads_hit_the_store_once()
    {
        using var provider = new ServiceCollection().AddCatalogue().BuildServiceProvider();
        var store = provider.GetRequiredService<ProductStore>();
        store.Add(Keyboard);
        var catalogue = provider.GetRequiredService<ProductCatalogue>();

        var products = new[]
        {
            await catalogue.GetProduct(Keyboard.Id),
            await catalogue.GetProduct(Keyboard.Id),
            await catalogue.GetProduct(Keyboard.Id),
        };

        // The first read missed and filled the cache; the other two were served from it.
        Assert.Equal(1, store.Reads);
        Assert.All(products, product => Assert.Equal(Keyboard, product));
    }

    [Fact]
    public async Task ChangePrice_removes_the_cached_entry_so_the_next_read_sees_the_new_price()
    {
        using var provider = new ServiceCollection().AddCatalogue().BuildServiceProvider();
        var store = provider.GetRequiredService<ProductStore>();
        store.Add(Keyboard);
        var catalogue = provider.GetRequiredService<ProductCatalogue>();

        await catalogue.GetProduct(Keyboard.Id);
        await catalogue.ChangePrice(Keyboard.Id, 39.99m);
        var afterChange = await catalogue.GetProduct(Keyboard.Id);

        // Without the removal, the cached 49.99 would be served until the entry expired.
        Assert.Equal(39.99m, afterChange.Price);
        Assert.Equal(2, store.Reads);
    }
}
