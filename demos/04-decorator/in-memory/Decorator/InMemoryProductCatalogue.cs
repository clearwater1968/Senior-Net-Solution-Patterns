namespace Decorator;

// The real catalogue. In production this is a database or a supplier's pricing API, slow enough
// that pricing the same product for every order line shows up; here a dictionary stands in for it.
// It knows nothing about caching, and the decorator around it does not change it.
public class InMemoryProductCatalogue : IProductCatalogue
{
    private readonly Dictionary<string, decimal> _prices = new()
    {
        ["SKU-001"] = 12.50m,
        ["SKU-002"] = 4.99m,
    };

    public decimal GetPrice(string sku) =>
        _prices.TryGetValue(sku, out var price)
            ? price
            : throw new KeyNotFoundException($"No product with SKU '{sku}' is in the catalogue.");
}
