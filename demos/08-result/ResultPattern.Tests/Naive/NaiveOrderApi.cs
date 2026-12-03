using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ResultPattern.Tests.Naive;

// The same POST /orders and the same framework error handling as the demo, written the obvious
// way: the handler throws when the stock runs out, as if an empty shelf were a crash.
public static class NaiveOrderApi
{
    public sealed class OutOfStockException(string productId, int onHand, int ordered)
        : Exception($"Only {onHand} of {productId} in stock; {ordered} ordered.");

    public static async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton(new InMemoryStock(new() { ["KEYBOARD-01"] = 2 }));

        var app = builder.Build();
        app.UseExceptionHandler();

        app.MapPost("/orders", (PlaceOrderRequest request, InMemoryStock stock) =>
        {
            var onHand = stock.OnHand(request.ProductId) ?? 0;
            if (onHand < request.Quantity)
                throw new OutOfStockException(request.ProductId, onHand, request.Quantity);

            stock.Take(request.ProductId, request.Quantity);
            return TypedResults.Ok(new PlacedOrder(Guid.NewGuid(), request.ProductId, request.Quantity));
        });

        await app.StartAsync();
        return app;
    }
}
