using Microsoft.Extensions.Logging;

namespace MediatorPipeline.Tests.Naive;

// Written by copying NaivePlaceOrderHandler: the logging lines came along, the validation didn't.
// Nothing fails to compile and nothing looks wrong; the gap only shows when an empty order ID arrives.
public class NaiveCancelOrderHandler(OrderStore store, ILogger<NaiveCancelOrderHandler> logger)
{
    public Result<string> Handle(CancelOrder request)
    {
        store.CancelledOrderIds.Add(request.OrderId);

        logger.LogInformation("{Request}: {Outcome}", nameof(CancelOrder), "ok");
        return Result<string>.Success(request.OrderId);
    }
}
