namespace Outbox;

// Just enough of an order to save: the pattern is about what is saved with it, not about the order itself.
public sealed record Order(Guid Id, decimal Total);
