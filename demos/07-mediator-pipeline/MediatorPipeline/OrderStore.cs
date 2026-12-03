namespace MediatorPipeline;

public sealed record PlacedOrder(string OrderId, string Customer, int Quantity);

// In-memory stand-in for the Ordering database. Cancellations are recorded for the warehouse to act on.
public sealed class OrderStore
{
    public List<PlacedOrder> Orders { get; } = [];

    public List<string> CancelledOrderIds { get; } = [];
}
