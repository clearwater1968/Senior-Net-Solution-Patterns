namespace AggregateValueObjects;

// The aggregate root: the only way to change an order's lines, so it can guard the order's rules.
public sealed class Order(Guid id, string currency)
{
    // Private and exposed read-only: no caller can add or remove a line behind the order's back.
    private readonly List<OrderLine> _lines = [];

    public Guid Id { get; } = id;

    public string Currency { get; } = currency;

    public bool IsConfirmed { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public Money Total => _lines.Aggregate(new Money(0m, Currency), (sum, line) => sum + line.Total);

    public void AddLine(string productId, Quantity quantity, Money unitPrice)
    {
        // PATTERN: the root checks the rule on every change, so a confirmed order can't be altered.
        if (IsConfirmed)
            throw new DomainException("order-already-confirmed", $"Order {Id} is already confirmed.");
        if (unitPrice.Currency != Currency)
            throw new DomainException("currency-mismatch", $"Order {Id} is in {Currency}, not {unitPrice.Currency}.");

        _lines.Add(new OrderLine(productId, quantity, unitPrice));
    }

    public void Confirm() => IsConfirmed = true;
}

// A line only exists inside its order; its Quantity and Money are already valid by construction.
public sealed record OrderLine(string ProductId, Quantity Quantity, Money UnitPrice)
{
    public Money Total => UnitPrice * Quantity;
}
