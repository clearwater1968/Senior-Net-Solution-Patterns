namespace VerticalSlices.Features.CancelOrder;

// PATTERN: its own request type, even though PlaceOrderRequest is public and one using away: reusing it would tie the slices together.
public record CancelOrderRequest(Guid OrderId);
