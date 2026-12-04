namespace RepositoryVsDbContext;

// The repository version: the handler knows only the two interfaces, never EF Core,
// so a unit test can hand it in-memory fakes.
public sealed class ConfirmOrderWithRepository(IOrderRepository orders, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetAsync(orderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {orderId} was not found.");

        order.Confirm();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
