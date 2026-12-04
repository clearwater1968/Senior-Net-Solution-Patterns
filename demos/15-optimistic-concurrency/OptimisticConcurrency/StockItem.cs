namespace OptimisticConcurrency;

// Units of one product that orders can still reserve.
public sealed class StockItem(Guid id, string sku, int available)
{
    public Guid Id { get; private set; } = id;

    public string Sku { get; private set; } = sku;

    public int Available { get; private set; } = available;

    // Returns false instead of throwing: an empty shelf is an expected outcome, not a crash.
    public bool Reserve()
    {
        if (Available == 0)
            return false;

        Available--;
        return true;
    }
}
