using Microsoft.EntityFrameworkCore;
using Xunit;

namespace RepositoryVsDbContext.Tests;

// Neither version is naive: the pattern is contested. The pair shows both save the same state;
// the third test shows the mistake the repository rules out.
public class ProofTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // xUnit makes a new instance per test, so every test gets a fresh database.
    private readonly DbContextOptions<OrderingDbContext> _options = new DbContextOptionsBuilder<OrderingDbContext>()
        .UseNpgsql(postgres.NewDatabaseConnectionString())
        .Options;

    [Fact]
    public async Task Repository_version_confirms_the_order()
    {
        var ct = TestContext.Current.CancellationToken;
        var orderId = await SeedOrderWithTwoLinesAsync(ct);

        await using (var db = new OrderingDbContext(_options))
        {
            var handler = new ConfirmOrderWithRepository(new OrderRepository(db), db);
            await handler.HandleAsync(orderId, ct);
        }

        await AssertConfirmedWithLinesIntactAsync(orderId, ct);
    }

    [Fact]
    public async Task DbContext_version_confirms_the_order()
    {
        var ct = TestContext.Current.CancellationToken;
        var orderId = await SeedOrderWithTwoLinesAsync(ct);

        await using (var db = new OrderingDbContext(_options))
        {
            await new ConfirmOrderWithDbContext(db).HandleAsync(orderId, ct);
        }

        await AssertConfirmedWithLinesIntactAsync(orderId, ct);
    }

    [Fact]
    public async Task DbContext_query_that_forgets_include_rejects_a_valid_order()
    {
        var ct = TestContext.Current.CancellationToken;
        var orderId = await SeedOrderWithTwoLinesAsync(ct);

        await using var db = new OrderingDbContext(_options);
        // The mistake lives here, in the test, never in the demo: the query has no Include(o => o.Lines).
        var order = await db.Orders.SingleAsync(o => o.Id == orderId, ct);

        // The order has two lines in the database, but none were loaded, so Confirm() sees an empty order.
        Assert.Empty(order.Lines);
        var refused = Assert.Throws<DomainException>(order.Confirm);
        Assert.Equal("order-has-no-lines", refused.Code);
    }

    private async Task<Guid> SeedOrderWithTwoLinesAsync(CancellationToken ct)
    {
        await using var db = new OrderingDbContext(_options);
        await db.Database.EnsureCreatedAsync(ct); // no migrations in a demo; a real app uses them

        var order = new Order(Guid.NewGuid());
        order.AddLine("KEYBOARD-01", new Quantity(2));
        order.AddLine("MOUSE-01", new Quantity(1));
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return order.Id;
    }

    // A fresh context reads what was saved, not what an earlier context still tracks.
    private async Task AssertConfirmedWithLinesIntactAsync(Guid orderId, CancellationToken ct)
    {
        await using var db = new OrderingDbContext(_options);
        var saved = await db.Orders.Include(o => o.Lines).SingleAsync(o => o.Id == orderId, ct);

        Assert.True(saved.IsConfirmed);
        Assert.Equal(
            ["KEYBOARD-01 x2", "MOUSE-01 x1"],
            saved.Lines.Select(line => $"{line.ProductId} x{line.Quantity}").Order());
    }
}
