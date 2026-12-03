using Microsoft.AspNetCore.Diagnostics;

namespace GlobalErrorHandling;

// One place that turns any unhandled exception into the same problem response,
// so no endpoint needs its own try/catch.
public class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // PATTERN: log here. Once a registered handler handles the exception, the middleware skips its own error log,
        // so without this line the crash would reach the client with a trace ID that leads to nothing in the logs.
        logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        // PATTERN: write through the problem-details service, so every crash gets the same body shape and a traceId,
        // and the client never sees the exception message or stack trace.
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext });
    }
}
