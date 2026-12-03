using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GlobalErrorHandling.Tests.Naive;

// The same POST /orders written the obvious way: no exception handler and no problem-details service,
// so an exception is left to the server.
public static class NaiveOrderingApp
{
    public static WebApplication Create(IOrderStore store)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });

        // Kestrel on a free loopback port, not the test server: the test server hands an unhandled exception
        // back to the test's HttpClient, while a real server turns it into the response a real client gets.
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(store);

        var app = builder.Build();

        app.MapPost("/orders", (PlaceOrder request, IOrderStore orders) =>
        {
            var order = orders.Add(request);
            return TypedResults.Created($"/orders/{order.Id}", order);
        });

        return app;
    }
}
