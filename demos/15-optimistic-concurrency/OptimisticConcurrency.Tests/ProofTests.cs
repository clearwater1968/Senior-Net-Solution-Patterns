using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OptimisticConcurrency.Tests.Naive;
using Xunit;

namespace OptimisticConcurrency.Tests;

// Two customers reserve the last keyboard at the same moment. xUnit makes a new instance per test,
// so each test gets its own database and its own barrier.
public class ProofTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private readonly string _connectionString = postgres.NewDatabaseConnectionString();
    private readonly SaveChangesBarrier _barrier = new();

    [Fact]
    public async Task Without_version_check_two_parallel_reservations_oversell()
    {
        var ct = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<NaiveInventoryDbContext>().UseNpgsql(_connectionString).Options;

        // Seeded outside the app, so this save never reaches the barrier.
        var itemId = Guid.NewGuid();
        await using (var db = new NaiveInventoryDbContext(options))
        {
            await db.Database.EnsureCreatedAsync(ct); // no migrations in a demo; a real app uses them
            db.StockItems.Add(new NaiveStockItem(itemId, "KEYBOARD-01", available: 1));
            await db.SaveChangesAsync(ct);
        }

        await using var app = await NaiveInventoryApi.StartAsync(_connectionString, _barrier);
        using var client = app.GetTestClient();

        var responses = await ReserveTwiceInParallelAsync(client, itemId, ct);

        // Two customers were promised the one keyboard: the second UPDATE overwrote the first.
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        await using (var db = new NaiveInventoryDbContext(options))
            Assert.Equal(0, (await db.StockItems.SingleAsync(ct)).Available);
    }

    [Fact]
    public async Task With_version_check_second_reservation_gets_conflict()
    {
        var ct = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(_connectionString).Options;

        // Seeded through a separate context, so this save never reaches the barrier.
        var itemId = Guid.NewGuid();
        await using (var db = new InventoryDbContext(options))
        {
            await db.Database.EnsureCreatedAsync(ct); // no migrations in a demo; a real app uses them
            db.StockItems.Add(new StockItem(itemId, "KEYBOARD-01", available: 1));
            await db.SaveChangesAsync(ct);
        }

        // The demo's real Program.cs; the test adds only its database and the barrier.
        await using var factory = new WebApplicationFactory<Program>();
        await using var app = factory.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:Inventory", _connectionString)
            .UseSetting("Logging:LogLevel:Default", "Warning") // or EF Core's SQL logs flood dotnet test
            .ConfigureTestServices(services =>
                services.ConfigureDbContext<InventoryDbContext>(o => o.AddInterceptors(_barrier))));
        using var client = app.CreateClient();

        var responses = await ReserveTwiceInParallelAsync(client, itemId, ct);

        // One customer gets the keyboard; the other is told the stock changed and can try again.
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        var problem = await conflict.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        Assert.Equal("The stock changed; try again", problem?.Title);
        await using (var db = new InventoryDbContext(options))
            Assert.Equal(0, (await db.StockItems.SingleAsync(ct)).Available);
    }

    private static Task<HttpResponseMessage[]> ReserveTwiceInParallelAsync(HttpClient client, Guid itemId, CancellationToken ct) =>
        Task.WhenAll(
            client.PostAsync($"/stock-items/{itemId}/reservations", content: null, ct),
            client.PostAsync($"/stock-items/{itemId}/reservations", content: null, ct));
}
