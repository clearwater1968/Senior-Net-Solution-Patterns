// Shared by every slice: the only code slices may both depend on. Enforced by ProofTests.
namespace VerticalSlices.Orders;

public enum OrderStatus { Placed, Cancelled }

public record Order(Guid Id, string CustomerId, decimal Total, OrderStatus Status);
