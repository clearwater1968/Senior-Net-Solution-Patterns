namespace DependencyInjection;

// Places an order through the request's unit of work. Its lifetime must not outlive
// the unit of work it receives: see OrderingRegistration.
public class OrderPlacementService(OrderingUnitOfWork unitOfWork)
{
    // The unit of work this service holds, so a caller can check which request's unit of work it is.
    public OrderingUnitOfWork UnitOfWork { get; } = unitOfWork;

    public void PlaceOrder(string orderNumber) => UnitOfWork.Add(orderNumber);
}
