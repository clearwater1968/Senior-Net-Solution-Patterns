namespace AggregateValueObjects;

// Thrown when a change would break one of the model's rules. Code is stable and machine-readable,
// so the application service can turn it into an Error without parsing the message.
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
