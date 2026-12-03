namespace VerticalSlices.Tests.Naive.Features.PlaceOrder;

// The place-order slice of the naive version: only its request type matters here,
// because the cancel-order slice reaches over and reuses it.
public record NaivePlaceOrderRequest(string CustomerId, decimal Total);
