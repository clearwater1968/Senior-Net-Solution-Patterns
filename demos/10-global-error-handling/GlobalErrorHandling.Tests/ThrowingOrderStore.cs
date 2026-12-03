namespace GlobalErrorHandling.Tests;

// The crash both proof tests need: the store fails the way a lost database connection would.
public class ThrowingOrderStore : IOrderStore
{
    public Order Add(PlaceOrder request) => throw new InvalidOperationException("Order store unavailable");
}
