using Xunit;

namespace AggregateValueObjects.Tests;

public class OrderServiceTests
{
    [Fact]
    public void Order_service_returns_conflict_result_instead_of_throwing()
    {
        var order = new Order(Guid.NewGuid(), "EUR");
        order.AddLine("KEYBOARD-01", new Quantity(2), new Money(49.90m, "EUR"));
        order.Confirm();

        // If the DomainException escaped the service, this call would throw and fail the test.
        var result = new OrderService().AddLine(order, "MOUSE-01", new Quantity(1), new Money(19.90m, "EUR"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Equal("order-already-confirmed", result.Error.Code);
        Assert.Single(order.Lines);
    }
}
