// Copied from demos/11-aggregate-value-objects, trimmed: no Money or Confirm(), plus recorded domain events.
namespace DomainEvents;

// The aggregate root. It records what happened to it; it doesn't know who reacts.
public sealed class Order(Guid id)
{
    // Backing fields EF Core reads and writes directly, so callers only ever see read-only lists.
    private readonly List<OrderLine> _lines = [];
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; } = id;

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddLine(string productId, Quantity quantity) => _lines.Add(new OrderLine(productId, quantity));

    // Placing the order only records the fact. Reserving stock is Inventory's job, done by a handler.
    public void Place() => _domainEvents.Add(new OrderPlaced(Id, [.. _lines]));

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// A line only exists inside its order; its Quantity is already valid by construction.
public sealed record OrderLine(string ProductId, Quantity Quantity);
