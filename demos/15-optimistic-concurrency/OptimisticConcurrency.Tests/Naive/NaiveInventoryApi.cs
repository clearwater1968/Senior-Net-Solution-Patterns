using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace OptimisticConcurrency.Tests.Naive;

// The same POST /stock-items/{id}/reservations as the demo, written the obvious way: load, reserve, save.
// The entity has no concurrency token, so the UPDATE matches on the Id alone and nothing can conflict.
public static class NaiveInventoryApi
{
    public static async Task<WebApplication> StartAsync(string connectionString, IInterceptor barrier)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Warning); // or EF Core's SQL logs flood dotnet test
        builder.Services.AddDbContext<NaiveInventoryDbContext>(options =>
            options.UseNpgsql(connectionString).AddInterceptors(barrier));

        var app = builder.Build();

        app.MapPost("/stock-items/{id:guid}/reservations", async (Guid id, NaiveInventoryDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.StockItems.FindAsync([id], cancellationToken);
            if (item is null)
                return Results.NotFound();

            if (!item.Reserve())
                return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Out of stock");

            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { item.Id, item.Available });
        });

        await app.StartAsync();
        return app;
    }
}
