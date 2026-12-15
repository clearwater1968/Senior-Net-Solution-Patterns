using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Outbox.Tests.Naive;
using Xunit;

namespace Outbox.Tests;

public class ProofTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // xUnit makes a new instance per test, so every test gets a fresh database.
    private readonly DbContextOptions<OrderingDbContext> _options = new DbContextOptionsBuilder<OrderingDbContext>()
        .UseNpgsql(postgres.NewDatabaseConnectionString())
        .Options;

    [Fact]
    public async Task Without_outbox_a_crash_after_saving_loses_the_event()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateDatabaseAsync(ct);
        var broker = new RecordingPublisher();

        await using (var db = new OrderingDbContext(_options))
        {
            var placeOrder = new NaivePlaceOrder(db, new CrashOnFirstCallPublisher(broker));
            await Assert.ThrowsAsync<SimulatedCrashException>(() => placeOrder.PlaceAsync(total: 129.90m, ct));
        }

        // The order was committed before the crash, but the broker got nothing,
        // and nothing in the database remembers that an event was owed: no restart can bring it back.
        await using var after = new OrderingDbContext(_options);
        Assert.Single(await after.Orders.ToListAsync(ct));
        Assert.Empty(broker.Published);
        Assert.Empty(await after.OutboxMessages.ToListAsync(ct));
    }

    [Fact]
    public async Task With_outbox_the_event_is_delivered_after_restart()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateDatabaseAsync(ct);

        OrderPlaced placed;
        await using (var db = new OrderingDbContext(_options))
        {
            placed = await new PlaceOrder(db).PlaceAsync(total: 129.90m, ct);
        }

        // The first relay pass crashes at the publish, so the row is never marked as processed.
        var broker = new RecordingPublisher();
        await using (var db = new OrderingDbContext(_options))
        {
            var relay = new OutboxRelay(db, new CrashOnFirstCallPublisher(broker));
            await Assert.ThrowsAsync<SimulatedCrashException>(() => relay.PublishPendingAsync(ct));
        }

        await using (var db = new OrderingDbContext(_options))
        {
            Assert.Single(await db.Orders.Where(o => o.Id == placed.OrderId).ToListAsync(ct));
            var pending = Assert.Single(await db.OutboxMessages.ToListAsync(ct));
            Assert.Null(pending.ProcessedAt);
        }

        // "Restart": a new relay, a new DbContext and a broker that works. Only the database carried the event over.
        var restartedBroker = new RecordingPublisher();
        await using (var db = new OrderingDbContext(_options))
        {
            await new OutboxRelay(db, restartedBroker).PublishPendingAsync(ct);
        }

        var published = Assert.Single(restartedBroker.Published);
        Assert.Equal(nameof(OrderPlaced), published.Type);
        Assert.Equal(placed.MessageId, published.MessageId);
        Assert.Equal(placed, JsonSerializer.Deserialize<OrderPlaced>(published.Payload));
        Assert.Empty(broker.Published);

        await using (var db = new OrderingDbContext(_options))
        {
            var processed = Assert.Single(await db.OutboxMessages.ToListAsync(ct));
            Assert.NotNull(processed.ProcessedAt);
        }
    }

    private async Task CreateDatabaseAsync(CancellationToken ct)
    {
        await using var db = new OrderingDbContext(_options);
        await db.Database.EnsureCreatedAsync(ct); // no migrations in a demo; a real app uses them
    }
}
