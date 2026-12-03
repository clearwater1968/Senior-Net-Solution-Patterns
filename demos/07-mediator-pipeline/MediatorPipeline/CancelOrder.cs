using FluentValidation;

namespace MediatorPipeline;

public sealed record CancelOrder(string OrderId);

public sealed class CancelOrderValidator : AbstractValidator<CancelOrder>
{
    public CancelOrderValidator() => RuleFor(cancel => cancel.OrderId).NotEmpty();
}

// Only the business step: validation and logging happen in the pipeline around it.
public sealed class CancelOrderHandler(OrderStore store) : IRequestHandler<CancelOrder, string>
{
    public Task<Result<string>> Handle(CancelOrder request, CancellationToken ct)
    {
        store.CancelledOrderIds.Add(request.OrderId);
        return Task.FromResult(Result<string>.Success(request.OrderId));
    }
}
