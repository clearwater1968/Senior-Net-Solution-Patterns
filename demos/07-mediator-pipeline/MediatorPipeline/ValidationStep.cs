using FluentValidation;

namespace MediatorPipeline;

public sealed class ValidationStep<TRequest, TValue>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineStep<TRequest, TValue>
{
    public async Task<Result<TValue>> Handle(TRequest request, Func<Task<Result<TValue>>> next, CancellationToken ct)
    {
        var messages = new List<string>();
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, ct);
            messages.AddRange(validation.Errors.Select(failure => failure.ErrorMessage));
        }

        // An invalid request is an expected outcome, not an exception: return a failure and never call the handler.
        // A request type with no validator has an empty list and passes straight through.
        return messages.Count > 0
            ? Result<TValue>.Failure(new Error("validation", string.Join("; ", messages), ErrorKind.Validation))
            : await next();
    }
}
