using SpecificationPattern.Tests.Naive;
using Xunit;

namespace SpecificationPattern.Tests;

public class ProofTests
{
    private const string Peripherals = "Peripherals";

    // Five products in one category: two can be ordered, one is active but out of stock,
    // two are discontinued. In memory, standing in for the DbSet<Product> a real catalogue queries.
    private static readonly IQueryable<Product> Catalogue = new[]
    {
        new Product("Keyboard", Peripherals, IsActive: true, StockOnHand: 12),
        new Product("Mouse", Peripherals, IsActive: true, StockOnHand: 3),
        new Product("Webcam", Peripherals, IsActive: true, StockOnHand: 0),
        new Product("Trackball", Peripherals, IsActive: false, StockOnHand: 4),
        new Product("Joystick", Peripherals, IsActive: false, StockOnHand: 0),
    }.AsQueryable();

    [Fact]
    public void Without_specification_listing_and_count_disagree()
    {
        var listing = NaiveCatalogueQueries.Listing(Catalogue, Peripherals);
        var count = NaiveCatalogueQueries.CountInCategory(Catalogue, Peripherals);

        // The page shows 2 products under a heading that says 3: the count's copy of the rule
        // forgot the stock check, so the Webcam nobody can order is counted.
        Assert.Equal(2, listing.Count);
        Assert.Equal(3, count);
    }

    [Fact]
    public void With_specification_listing_and_count_agree()
    {
        var listing = CatalogueQueries.Listing(Catalogue, Peripherals);
        var count = CatalogueQueries.CountInCategory(Catalogue, Peripherals);

        // Both queries take the rule from AvailableToOrderSpecification, so they cannot drift apart.
        Assert.Equal(["Keyboard", "Mouse"], listing.Select(p => p.Name));
        Assert.Equal(2, count);
    }

    [Fact]
    public void Specification_alone_accepts_only_active_products_in_stock()
    {
        var availableToOrder = new AvailableToOrderSpecification();

        // The rule on its own: no query and no list, one product at a time.
        Assert.True(availableToOrder.IsSatisfiedBy(new Product("Keyboard", "Peripherals", IsActive: true, StockOnHand: 5)));
        Assert.False(availableToOrder.IsSatisfiedBy(new Product("Mouse", "Peripherals", IsActive: true, StockOnHand: 0)));
        Assert.False(availableToOrder.IsSatisfiedBy(new Product("Trackball", "Peripherals", IsActive: false, StockOnHand: 5)));
    }
}
