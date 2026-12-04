// Copied from demos/11-aggregate-value-objects.
namespace RepositoryVsDbContext;

// Thrown when a change would break one of the model's rules. Code is stable and machine-readable.
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
