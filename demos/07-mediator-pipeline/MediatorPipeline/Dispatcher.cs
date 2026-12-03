using Microsoft.Extensions.DependencyInjection;

namespace MediatorPipeline;

// The caller names both type arguments, so the dispatcher needs no IRequest<T> marker and no reflection
// to find the handler: DI resolves the closed types directly.
public sealed class Dispatcher(IServiceProvider services)
{
    public Task<Result<TValue>> Send<TRequest, TValue>(TRequest request, CancellationToken ct = default)
    {
        var handler = services.GetRequiredService<IRequestHandler<TRequest, TValue>>();
        var steps = services.GetServices<IPipelineStep<TRequest, TValue>>();

        // Build from the inside out: start with the handler, then wrap the last registered step first,
        // so the first registered step ends up outermost.
        Func<Task<Result<TValue>>> next = () => handler.Handle(request, ct);
        foreach (var step in steps.Reverse())
        {
            var inner = next;
            next = () => step.Handle(request, inner, ct);
        }

        return next();
    }
}
