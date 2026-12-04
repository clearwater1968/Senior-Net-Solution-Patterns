using Microsoft.EntityFrameworkCore;

namespace RepositoryVsDbContext;

// One repository per aggregate root, shaped like a collection of orders. No generic IRepository<T>:
// it would expose every entity, lines included, and push "remember the Include" back to each caller.
public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken = default);

    void Add(Order order);
}

// Saves whatever the repositories changed, in one transaction.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed class OrderRepository(OrderingDbContext db) : IOrderRepository
{
    public Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        // PATTERN: the aggregate is loaded in this one place, always with its lines, so no handler can forget them.
        db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
