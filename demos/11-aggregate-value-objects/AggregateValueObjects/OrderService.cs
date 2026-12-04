namespace AggregateValueObjects;

// The application service: the bridge between a model that throws when a rule is broken and
// callers that expect a Result (pattern #8). In a real app it would load and save the order (#13).
public sealed class OrderService
{
    public Result<Order> AddLine(Order order, string productId, Quantity quantity, Money unitPrice)
    {
        try
        {
            order.AddLine(productId, quantity, unitPrice);
            return Result<Order>.Success(order);
        }
        catch (DomainException refused)
        {
            // PATTERN: a broken rule is an expected outcome for the caller, so it leaves as a Conflict, not a throw.
            return Result<Order>.Failure(new Error(refused.Code, refused.Message, ErrorKind.Conflict));
        }
    }
}
