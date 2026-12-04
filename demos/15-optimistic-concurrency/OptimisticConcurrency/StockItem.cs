using System.ComponentModel.DataAnnotations;

namespace OptimisticConcurrency;

// Units of one product that orders can still reserve.
public sealed class StockItem(Guid id, string sku, int available)
{
    public Guid Id { get; private set; } = id;

    public string Sku { get; private set; } = sku;

    public int Available { get; private set; } = available;

    // The concurrency token. Npgsql maps a [Timestamp] uint to Postgres' xmin system column, which changes on every
    // update, so EF Core adds "AND xmin = <the value it read>" to the UPDATE. No column is added to the table.
    // PATTERN: the token is what makes the second writer's UPDATE match no row, so its save fails instead of overwriting.
    [Timestamp]
    public uint Version { get; private set; }

    // Returns false instead of throwing: an empty shelf is an expected outcome, not a crash.
    public bool Reserve()
    {
        if (Available == 0)
            return false;

        Available--;
        return true;
    }
}
