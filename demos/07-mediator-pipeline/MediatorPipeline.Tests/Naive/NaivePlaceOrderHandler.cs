using Microsoft.Extensions.Logging;

namespace MediatorPipeline.Tests.Naive;

// The obvious first version: no dispatcher, and the handler validates and logs for itself.
// Fine on its own; the trouble starts when the next handler is written by copying this one.
public class NaivePlaceOrderHandler(OrderStore store, ILogger<NaivePlaceOrderHandler> logger)
{
    public Result<string> Handle(PlaceOrder request)
    {
        if (string.IsNullOrEmpty(request.Customer) || request.Quantity <= 0)
        {
            logger.LogInformation("{Request}: {Outcome}", nameof(PlaceOrder), "validation");
            return Result<string>.Failure(new Error("validation", "Customer and a positive quantity are required.", ErrorKind.Validation));
        }

        var orderId = $"ORD-{store.Orders.Count + 1}";
        store.Orders.Add(new PlacedOrder(orderId, request.Customer, request.Quantity));

        logger.LogInformation("{Request}: {Outcome}", nameof(PlaceOrder), "ok");
        return Result<string>.Success(orderId);
    }
}
