using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace Idempotency.Tests.Naive;

// The same POST /payments as the demo, written the obvious way: every request charges. The client's
// Idempotency-Key header arrives but nothing reads it, so a retry after a timeout charges the customer again.
public static class NaivePaymentsApi
{
    public static async Task<WebApplication> StartAsync(IPaymentGateway gateway)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Warning); // as the demo's tests set for Program.cs

        var app = builder.Build();

        app.MapPost("/payments", async (PaymentRequest request, CancellationToken cancellationToken) =>
        {
            await gateway.ChargeAsync(request.OrderId, request.Amount, request.Currency, cancellationToken);
            return Results.Json(new PaymentCreated(Guid.NewGuid()), statusCode: StatusCodes.Status201Created);
        });

        await app.StartAsync();
        return app;
    }
}
