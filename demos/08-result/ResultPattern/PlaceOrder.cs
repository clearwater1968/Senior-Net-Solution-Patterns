namespace ResultPattern;

public sealed record PlaceOrderRequest(string ProductId, int Quantity);

public sealed record PlacedOrder(Guid OrderId, string ProductId, int Quantity);

public sealed class PlaceOrderHandler(InMemoryStock stock)
{
    public Result<PlacedOrder> Handle(PlaceOrderRequest request)
    {
        if (request.Quantity < 1)
            return Result<PlacedOrder>.Failure(
                new Error("invalid-quantity", "Order at least one unit.", ErrorKind.Validation));

        var onHand = stock.OnHand(request.ProductId);
        if (onHand is null)
            return Result<PlacedOrder>.Failure(
                new Error("product-not-found", $"Product {request.ProductId} does not exist.", ErrorKind.NotFound));

        // PATTERN: running out of stock is an expected business outcome, so it is returned as a typed
        // error instead of thrown. The caller has to handle it, and nothing unwinds the stack.
        if (onHand < request.Quantity)
            return Result<PlacedOrder>.Failure(new Error(
                "out-of-stock",
                $"Only {onHand} of {request.ProductId} in stock; {request.Quantity} ordered.",
                ErrorKind.Conflict));

        stock.Take(request.ProductId, request.Quantity);
        return Result<PlacedOrder>.Success(new PlacedOrder(Guid.NewGuid(), request.ProductId, request.Quantity));
    }
}
