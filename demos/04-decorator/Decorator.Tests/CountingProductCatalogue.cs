namespace Decorator.Tests;

// Stands in for the slow catalogue and counts how often it is asked,
// so a test can see whether a lookup reached the source or was served from the cache.
public class CountingProductCatalogue : IProductCatalogue
{
    public int Calls { get; private set; }

    public decimal GetPrice(string sku)
    {
        Calls++;
        return 12.50m;
    }
}
