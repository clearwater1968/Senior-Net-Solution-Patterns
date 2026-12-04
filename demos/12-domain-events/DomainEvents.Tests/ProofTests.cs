using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DomainEvents.Tests;

public class ProofTests
{
    private const string ProductId = "KEYBOARD-01";

    [Fact]
    public async Task With_domain_events_order_and_stock_are_saved_together()
    {
        var ct = TestContext.Current.CancellationToken;
        // An in-memory SQLite database lives only while its connection is open, so the test holds one open.
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var services = new ServiceCollection().AddOrdering(connection).BuildServiceProvider(validateScopes: true);
        await SeedStock(services, available: 2, ct);

        var orderId = Guid.NewGuid();
        using (var scope = services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
            var order = new Order(orderId);
            order.AddLine(ProductId, new Quantity(3));
            order.Place();
            db.Orders.Add(order);

            // The OrderPlaced handler can't reserve 3 of 2, so the whole save fails.
            await Assert.ThrowsAsync<OutOfStockException>(() => db.SaveChangesAsync(ct));
        }

        // A second context on the same connection sees what really reached the database.
        using var check = services.CreateScope();
        var fresh = check.ServiceProvider.GetRequiredService<OrderingDbContext>();
        Assert.False(await fresh.Orders.AnyAsync(o => o.Id == orderId, ct));
        Assert.Equal(2, (await fresh.StockItems.SingleAsync(ct)).Available);
    }

    private static async Task SeedStock(ServiceProvider services, int available, CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
        await db.Database.EnsureCreatedAsync(ct);
        db.StockItems.Add(new StockItem(ProductId, available));
        await db.SaveChangesAsync(ct);
    }
}
