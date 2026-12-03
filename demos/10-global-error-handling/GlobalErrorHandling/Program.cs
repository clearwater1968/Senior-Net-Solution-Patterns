using System.Diagnostics;
using GlobalErrorHandling;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();

// The framework already adds traceId as the full W3C id ("00-<trace id>-<span id>-01").
// PATTERN: the correlation ID is the request's trace ID, the one the caller sent in traceparent and every log
// line of this request carries, so keep only that bare 32-hex part: it pastes straight into a log search.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    // No Activity, no trace ID: leave the framework's value as it is rather than substitute HttpContext.TraceIdentifier,
    // a server request id that is not a trace ID and that no trace-ID log search would find.
    if (Activity.Current is { } activity)
        context.ProblemDetails.Extensions["traceId"] = activity.TraceId.ToString();
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// First in the pipeline, so it catches whatever any later middleware or endpoint throws.
app.UseExceptionHandler();

app.MapPost("/orders", (PlaceOrder request, IOrderStore store) =>
{
    var order = store.Add(request);
    return TypedResults.Created($"/orders/{order.Id}", order);
});

app.Run();
