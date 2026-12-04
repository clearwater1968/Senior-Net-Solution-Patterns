namespace AggregateValueObjects.Tests.Naive;

// The same order written the obvious way: a bag of public data. The rules live wherever someone
// remembers to check them, so any caller can put the order into a state the business forbids.
public sealed class NaiveOrder
{
    public Guid Id { get; set; }

    public bool IsConfirmed { get; set; }

    public List<NaiveOrderLine> Lines { get; set; } = [];

    public decimal Total => Lines.Sum(line => line.Quantity * line.UnitPrice);
}

public sealed class NaiveOrderLine
{
    public string ProductId { get; set; } = "";

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
