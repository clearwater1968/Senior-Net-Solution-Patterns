namespace DependencyInjection;

// Places an order through the request's unit of work. Its lifetime must not outlive
// the unit of work it receives: see OrderingRegistration.
public class OrderPlacementService(OrderingUnitOfWork unitOfWork)
{
    // Returns the orders pending in this request's unit of work, so a caller can see what it holds.
    public IReadOnlyList<string> PlaceOrder(string orderNumber)
    {
        unitOfWork.Add(orderNumber);
        return unitOfWork.PendingOrders;
    }
}
