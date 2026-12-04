using AggregateValueObjects.Tests.Naive;
using Xunit;

namespace AggregateValueObjects.Tests;

public class ProofTests
{
    private const string ProductId = "KEYBOARD-01";

    [Fact]
    public void Without_aggregate_an_order_can_reach_invalid_state()
    {
        var order = new NaiveOrder { Id = Guid.NewGuid() };

        // A raw int takes any number, so a line for -1 keyboards goes in without complaint.
        order.Lines.Add(new NaiveOrderLine { ProductId = ProductId, Quantity = -1, UnitPrice = 49.90m });
        order.IsConfirmed = true;

        // The flag is only data: nothing checks it before the public list is changed.
        order.Lines.Add(new NaiveOrderLine { ProductId = ProductId, Quantity = 1, UnitPrice = 49.90m });

        Assert.Equal(2, order.Lines.Count);
        Assert.Equal(-1, order.Lines[0].Quantity);
        Assert.True(order.IsConfirmed);
        Assert.Equal(0m, order.Total); // a confirmed order for one keyboard that costs nothing
    }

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

    [Fact]
    public void Order_service_returns_conflict_result_instead_of_throwing()
    {
        var order = new Order(Guid.NewGuid(), "EUR");
        order.AddLine(ProductId, new Quantity(2), new Money(49.90m, "EUR"));
        order.Confirm();

        // If the DomainException escaped the service, this call would throw and fail the test.
        var result = new OrderService().AddLine(order, "MOUSE-01", new Quantity(1), new Money(19.90m, "EUR"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Equal("order-already-confirmed", result.Error.Code);
        Assert.Single(order.Lines);
    }
}
