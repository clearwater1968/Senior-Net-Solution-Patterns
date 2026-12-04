// Copied from demos/11-aggregate-value-objects, trimmed: no Money or Result, and private setters so EF Core can map it.
namespace RepositoryVsDbContext;

// The aggregate root: the only way to change an order's lines, so it can guard the order's rules.
public sealed class Order(Guid id)
{
    // EF Core fills this backing field when the lines are loaded; callers only see a read-only view.
    private readonly List<OrderLine> _lines = [];

    public Guid Id { get; private set; } = id;

    public bool IsConfirmed { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public void AddLine(string productId, Quantity quantity)
    {
        if (IsConfirmed)
            throw new DomainException("order-already-confirmed", $"Order {Id} is already confirmed.");

        _lines.Add(new OrderLine(productId, quantity));
    }

    public void Confirm()
    {
        // An order loaded without its lines looks empty here, so this rule is what a forgotten Include breaks.
        if (_lines.Count == 0)
            throw new DomainException("order-has-no-lines", $"Order {Id} has no lines to confirm.");

        IsConfirmed = true;
    }
}

// A line only exists inside its order. A class, not a record: EF Core tracks entities by reference.
public sealed class OrderLine(string productId, Quantity quantity)
{
    public string ProductId { get; private set; } = productId;

    public Quantity Quantity { get; private set; } = quantity;
}
