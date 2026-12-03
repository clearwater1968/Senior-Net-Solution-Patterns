using Microsoft.AspNetCore.Http.HttpResults;
using ResultPattern;

var builder = WebApplication.CreateBuilder(args);

// Framework error handling only, with no custom handler: problem bodies get the same shape
// (and a traceId) as #10 Global error handling, whether they come from a Result or an exception.
builder.Services.AddProblemDetails();

// 2 keyboards in stock, so an order for 3 runs out.
builder.Services.AddSingleton(new InMemoryStock(new() { ["KEYBOARD-01"] = 2 }));
builder.Services.AddSingleton<PlaceOrderHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapPost("/orders", Results<Ok<PlacedOrder>, ProblemHttpResult> (PlaceOrderRequest request, PlaceOrderHandler handler) =>
{
    var result = handler.Handle(request);

    // PATTERN: the endpoint checks the result and maps a failure to a problem response;
    // the return type lists both outcomes, so neither can be forgotten.
    return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
});

app.Run();
