using DomainEvents.Tests.Naive;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DomainEvents.Tests;

// xUnit builds a new instance per test, so each test gets its own database.
public class ProofTests : IAsyncLifetime
{
    private const string ProductId = "KEYBOARD-01";

    // An in-memory SQLite database lives only while its connection is open, so each test holds one open.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private ServiceProvider _services = null!;

    [Fact]
    public async Task Without_domain_events_an_order_is_saved_without_its_stock()
    {
        var ct = TestContext.Current.CancellationToken;
        var orderId = Guid.NewGuid();

        using (var scope = _services.CreateScope())
        {
            var placeOrder = new NaivePlaceOrder(scope.ServiceProvider.GetRequiredService<OrderingDbContext>());

            // The order's own save succeeds; then Reserve throws, so the second save never runs.
            await Assert.ThrowsAsync<OutOfStockException>(
                () => placeOrder.Handle(orderId, ProductId, new Quantity(3), ct));
        }

        // A second context on the same connection sees only what really reached the database.
        await using var check = _services.CreateAsyncScope();
        var fresh = check.ServiceProvider.GetRequiredService<OrderingDbContext>();
        Assert.True(await fresh.Orders.AnyAsync(o => o.Id == orderId, ct)); // an order nobody can ship
        Assert.Equal(2, (await fresh.StockItems.SingleAsync(ct)).Available);
    }

    [Fact]
    public async Task With_domain_events_order_and_stock_are_saved_together()
    {
        var ct = TestContext.Current.CancellationToken;
        var orderId = Guid.NewGuid();

        using (var scope = _services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
            var order = new Order(orderId);
            order.AddLine(ProductId, new Quantity(3));
            order.Place();
            db.Orders.Add(order);

            // The OrderPlaced handler can't reserve 3 of 2, so the one save fails as a whole.
            await Assert.ThrowsAsync<OutOfStockException>(() => db.SaveChangesAsync(ct));
        }

        // A second context on the same connection sees only what really reached the database.
        await using var check = _services.CreateAsyncScope();
        var fresh = check.ServiceProvider.GetRequiredService<OrderingDbContext>();
        Assert.False(await fresh.Orders.AnyAsync(o => o.Id == orderId, ct));
        Assert.Equal(2, (await fresh.StockItems.SingleAsync(ct)).Available);
    }

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync();
        _services = new ServiceCollection().AddOrdering(_connection).BuildServiceProvider(validateScopes: true);

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.StockItems.Add(new StockItem(ProductId, available: 2));
        await db.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
