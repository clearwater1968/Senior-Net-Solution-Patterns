using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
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

    private static Task<HttpResponseMessage[]> ReserveTwiceInParallelAsync(HttpClient client, Guid itemId, CancellationToken ct) =>
        Task.WhenAll(
            client.PostAsync($"/stock-items/{itemId}/reservations", content: null, ct),
            client.PostAsync($"/stock-items/{itemId}/reservations", content: null, ct));
}
