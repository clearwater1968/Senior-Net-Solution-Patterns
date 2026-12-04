using Microsoft.EntityFrameworkCore;

namespace OptimisticConcurrency.Tests.Naive;

// The demo's StockItem with no Version: nothing tells EF Core the row may change after it was read.
public sealed class NaiveStockItem(Guid id, string sku, int available)
{
    public Guid Id { get; private set; } = id;

    public string Sku { get; private set; } = sku;

    public int Available { get; private set; } = available;

    public bool Reserve()
    {
        if (Available == 0)
            return false;

        Available--;
        return true;
    }
}

public sealed class NaiveInventoryDbContext(DbContextOptions<NaiveInventoryDbContext> options) : DbContext(options)
{
    public DbSet<NaiveStockItem> StockItems => Set<NaiveStockItem>();
}
