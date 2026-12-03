using Microsoft.Extensions.Logging;

namespace MediatorPipeline;

public sealed class LoggingStep<TRequest, TValue>(ILogger<LoggingStep<TRequest, TValue>> logger)
    : IPipelineStep<TRequest, TValue>
{
    public async Task<Result<TValue>> Handle(TRequest request, Func<Task<Result<TValue>>> next, CancellationToken ct)
    {
        var result = await next();

        // Logged on the way out, so the entry carries the outcome, including a failure from an inner step.
        logger.LogInformation("{Request}: {Outcome}", typeof(TRequest).Name, result.IsSuccess ? "ok" : result.Error.Code);
        return result;
    }
}
