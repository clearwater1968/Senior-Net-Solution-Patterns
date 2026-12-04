// Copied from demos/08-result with the same public shape; only the namespace differs.
using System.Diagnostics.CodeAnalysis;

namespace AggregateValueObjects;

// The kinds of expected failure a caller can act on. The kind, not the message, decides the HTTP status.
public enum ErrorKind { Validation, NotFound, Conflict }

// Code is stable and machine-readable (it becomes the problem's `type`); Message is for people.
public sealed record Error(string Code, string Message, ErrorKind Kind);

// Either a value or an error, never both. The attributes let the compiler check that callers
// look at IsSuccess before they read Value or Error.
public sealed class Result<T>
{
    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
    }

    private Result(Error error)
    {
        IsSuccess = false;
        Error = error;
    }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public T? Value { get; }

    public Error? Error { get; }

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(Error error) => new(error);
}
