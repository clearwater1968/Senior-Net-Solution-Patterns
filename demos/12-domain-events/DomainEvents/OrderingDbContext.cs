using Microsoft.EntityFrameworkCore;

namespace DomainEvents;

public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options, DomainEventDispatcher dispatcher)
    : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<StockItem> StockItems => Set<StockItem>();

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var orders = ChangeTracker.Entries<Order>().Select(entry => entry.Entity).ToList();
        var domainEvents = orders.SelectMany(order => order.DomainEvents).ToList();

        // Cleared before dispatching, so a handler that saves again can't dispatch the same event twice.
        orders.ForEach(order => order.ClearDomainEvents());

        // PATTERN: handlers run before the base save, so their changes join this one save:
        // the order and its stock reservation are written together, and a handler that throws stops both.
        foreach (var domainEvent in domainEvents)
            await dispatcher.Dispatch(domainEvent, ct);

        return await base.SaveChangesAsync(ct);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.Ignore(o => o.DomainEvents); // in-memory only, never a column
            order.OwnsMany(o => o.Lines, line =>
            {
                line.Property<int>("Id"); // a database-only key: the model's OrderLine needs none
                line.HasKey("Id");
                line.Property(l => l.Quantity).HasConversion(q => q.Value, value => new Quantity(value));
            });
        });
        modelBuilder.Entity<StockItem>().HasKey(s => s.ProductId);
    }
}
