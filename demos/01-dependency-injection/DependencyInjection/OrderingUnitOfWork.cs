namespace DependencyInjection;

// Stands in for an EF Core DbContext: it collects the changes of one request until they are saved.
// Like a DbContext it is not thread-safe and must live for one request (scope) only.
public class OrderingUnitOfWork
{
    private readonly List<string> _pendingOrders = [];

    public IReadOnlyList<string> PendingOrders => _pendingOrders;

    public void Add(string orderNumber) => _pendingOrders.Add(orderNumber);
}
