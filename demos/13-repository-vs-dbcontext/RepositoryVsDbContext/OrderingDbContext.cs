using Microsoft.EntityFrameworkCore;

namespace RepositoryVsDbContext;

// Both versions share this context. It is already a unit of work (it tracks changes and saves them in one
// transaction), so implementing IUnitOfWork costs nothing: DbContext.SaveChangesAsync already matches it.
public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Lines are a plain one-to-many, not owned: owned collections load with their owner, so Include would not matter.
        modelBuilder.Entity<Order>().HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId");

        modelBuilder.Entity<OrderLine>(line =>
        {
            line.Property<int>("Id"); // a database key the domain never sees
            line.HasKey("Id");
            line.Property(l => l.Quantity).HasConversion(quantity => quantity.Value, value => new Quantity(value));
        });
    }
}
