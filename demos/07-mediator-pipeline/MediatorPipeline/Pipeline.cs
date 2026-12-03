namespace MediatorPipeline;

public interface IRequestHandler<TRequest, TValue>
{
    Task<Result<TValue>> Handle(TRequest request, CancellationToken ct);
}

// A step wraps whatever comes after it: it can act before calling next, after it, or instead of it.
public interface IPipelineStep<TRequest, TValue>
{
    Task<Result<TValue>> Handle(TRequest request, Func<Task<Result<TValue>>> next, CancellationToken ct);
}
