using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ResultPattern;

// The one place where a business error becomes HTTP. Handlers know nothing about status codes.
public static class ErrorProblemMapping
{
    public static ProblemHttpResult ToProblem(this Error error)
    {
        // PATTERN: the error's kind picks the status code in one switch, at the edge, so every
        // endpoint maps the same kind of failure to the same status.
        var statusCode = error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            // A kind with no status is a bug in this file, not a business failure, so it may throw.
            _ => throw new UnreachableException($"No status code for {error.Kind}."),
        };

        return TypedResults.Problem(
            title: error.Message,
            statusCode: statusCode,
            type: $"https://orderflow.example/errors/{error.Code}");
    }
}
