using FluentValidation;

namespace MediatorPipeline;

public sealed record PlaceOrder(string Customer, int Quantity);

public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrder>
{
    public PlaceOrderValidator()
    {
        RuleFor(order => order.Customer).NotEmpty();
        RuleFor(order => order.Quantity).GreaterThan(0);
    }
}

// Only the business step: validation and logging happen in the pipeline around it.
public sealed class PlaceOrderHandler(OrderStore store) : IRequestHandler<PlaceOrder, string>
{
    public Task<Result<string>> Handle(PlaceOrder request, CancellationToken ct)
    {
        var orderId = $"ORD-{store.Orders.Count + 1}";
        store.Orders.Add(new PlacedOrder(orderId, request.Customer, request.Quantity));
        return Task.FromResult(Result<string>.Success(orderId));
    }
}
