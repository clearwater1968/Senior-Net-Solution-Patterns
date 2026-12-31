// Copied from demos/11-aggregate-value-objects.
namespace StateMachine;

// Thrown when a change would break one of the model's rules. Code is stable and machine-readable,
// so a caller can tell which rule was broken without parsing the message.
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
