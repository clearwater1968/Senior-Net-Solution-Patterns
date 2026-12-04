using Xunit;

namespace SpecificationPattern.Tests;

public class ProofTests
{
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
