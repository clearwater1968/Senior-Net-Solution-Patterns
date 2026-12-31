namespace Decorator.Tests;

// Stands in for the slow catalogue and counts how often it is asked,
// so a test can see whether a lookup reached the source or was served from the cache.
public class CountingProductCatalogue : IProductCatalogue
{
    // The one price it ever returns, named so tests can compare against it.
    public const decimal Price = 12.50m;

    public int Calls { get; private set; }

    public decimal GetPrice(string sku)
    {
        Calls++;
        return Price;
    }
}
