using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Cqrs.Tests.Naive;
using Xunit;

namespace Cqrs.Tests;

// Both reads return the same catalogue, changed price included: the difference is cost, not correctness.
public class ProofTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // xUnit makes a new instance per test, so every test gets a fresh database.
    private readonly string _connectionString = postgres.NewDatabaseConnectionString();

    private readonly Guid _mouseId = Guid.NewGuid();

    // The mouse's price is the one ChangeProductPrice changed from 19.90: both reads must see the write.
    private static readonly CatalogueItem[] ExpectedCatalogue =
        [new("Keyboard", 49.90m), new("Monitor", 199.00m), new("Mouse", 24.90m)];

    // Wide text the catalogue never shows: the naive read pays to load it anyway.
    private static readonly string LongDescription = string.Concat(Enumerable.Repeat("Product page text. ", 200));

    [Fact]
    public async Task Without_cqrs_catalogue_read_tracks_products_and_loads_every_column()
    {
        var ct = TestContext.Current.CancellationToken;
        await SeedAndChangeMousePriceAsync(ct);

        var sql = new List<string>();
        await using var db = new CatalogueDbContext(ReadOptions(sql));
        var catalogue = await new NaiveGetCatalogue(db).HandleAsync(ct);

        Assert.Equal(ExpectedCatalogue, catalogue);
        Assert.Contains(sql, command => command.Contains("\"Description\""));
        Assert.Equal(3, db.ChangeTracker.Entries().Count());
    }

    [Fact]
    public async Task With_cqrs_catalogue_read_is_one_untracked_select_of_projected_columns()
    {
        var ct = TestContext.Current.CancellationToken;
        await SeedAndChangeMousePriceAsync(ct);

        var sql = new List<string>();
        await using var db = new CatalogueDbContext(ReadOptions(sql));
        var catalogue = await new GetCatalogue(db).HandleAsync(ct);

        Assert.Equal(ExpectedCatalogue, catalogue);
        var command = Assert.Single(sql);
        Assert.DoesNotContain("\"Description\"", command);
        Assert.Empty(db.ChangeTracker.Entries());
    }

    private async Task SeedAndChangeMousePriceAsync(CancellationToken ct)
    {
        var options = new DbContextOptionsBuilder<CatalogueDbContext>().UseNpgsql(_connectionString).Options;

        await using (var db = new CatalogueDbContext(options))
        {
            await db.Database.EnsureCreatedAsync(ct); // no migrations in a demo; a real app uses them
            db.Products.AddRange(
                new Product(Guid.NewGuid(), "Keyboard", 49.90m, LongDescription),
                new Product(Guid.NewGuid(), "Monitor", 199.00m, LongDescription),
                new Product(_mouseId, "Mouse", 19.90m, LongDescription));
            await db.SaveChangesAsync(ct);
        }

        await using (var db = new CatalogueDbContext(options))
        {
            await new ChangeProductPrice(db).HandleAsync(_mouseId, 24.90m, ct);
        }
    }

    // A fresh context that records every command it executes, so the test sees only the read's SQL.
    private DbContextOptions<CatalogueDbContext> ReadOptions(List<string> sql) =>
        new DbContextOptionsBuilder<CatalogueDbContext>()
            .UseNpgsql(_connectionString)
            .LogTo(sql.Add, [RelationalEventId.CommandExecuted], LogLevel.Information)
            .Options;
}
