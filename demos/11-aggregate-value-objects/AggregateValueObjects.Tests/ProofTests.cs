using Xunit;

namespace AggregateValueObjects.Tests;

public class ProofTests
{
    private const string ProductId = "KEYBOARD-01";

    [Fact]
    public void With_aggregate_invalid_order_state_cannot_be_created()
    {
        // A quantity that is not a positive number never exists, so no order line can carry one.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(0));

        // The order is the only way in to its lines, and it refuses changes once confirmed.
        var order = new Order(Guid.NewGuid(), "EUR");
        order.AddLine(ProductId, new Quantity(2), new Money(49.90m, "EUR"));
        order.Confirm();

        var refused = Assert.Throws<DomainException>(
            () => order.AddLine(ProductId, new Quantity(1), new Money(49.90m, "EUR")));
        Assert.Equal("order-already-confirmed", refused.Code);
        Assert.Single(order.Lines);
        Assert.Equal(new Money(99.80m, "EUR"), order.Total);
    }
}
