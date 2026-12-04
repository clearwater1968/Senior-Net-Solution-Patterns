using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Cqrs.Tests;

// Both reads return the same catalogue, changed price included: the difference is cost, not correctness.
public class ProofTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // xUnit makes a new instance per test, so every test gets a fresh database.
    private readonly string _connectionString = postgres.NewDatabaseConnectionString();

    private readonly Guid _mouseId = Guid.NewGuid();

    private static readonly CatalogueItem[] ExpectedCatalogue =
        [new("Keyboard", 49.90m), new("Monitor", 199.00m), new("Mouse", 24.90m)];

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

    private static readonly string LongDescription = string.Concat(Enumerable.Repeat("Product page text. ", 200));
}
