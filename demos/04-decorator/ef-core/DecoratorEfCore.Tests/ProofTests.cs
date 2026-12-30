using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DecoratorEfCore.Tests;

// xUnit builds a new instance per test, so each test gets its own database and its own recorded SQL.
public class ProofTests : IAsyncLifetime
{
    private const string Sku = "SKU-001";
    private const decimal Price = 12.50m;

    // An in-memory SQLite database lives only while its connection is open, so each test holds one open.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    // Every command the catalogue sends to the database.
    private readonly List<string> _sql = [];

    [Fact]
    public async Task Without_decorator_every_request_queries_the_database()
    {
        // The demo's wiring with the decorator taken out: the catalogue itself is the IProductCatalogue.
        await using var provider = BuildProvider(services =>
            services.AddScoped<IProductCatalogue, EfProductCatalogue>());

        var prices = await PriceInThreeRequests(provider);

        // Every request went to the database, though the price never changed.
        Assert.Equal(3, _sql.Count);
        Assert.All(prices, price => Assert.Equal(Price, price));
    }

    [Fact]
    public async Task With_decorator_three_requests_query_the_database_once()
    {
        await using var provider = BuildProvider();

        var prices = await PriceInThreeRequests(provider);

        // Each request had its own decorator, catalogue and DbContext;
        // only the singleton cache was shared, and that is enough to save two queries.
        Assert.Single(_sql);
        Assert.All(prices, price => Assert.Equal(Price, price));
    }

    // One scope per lookup, as ASP.NET Core creates one per request.
    private static async Task<List<decimal>> PriceInThreeRequests(ServiceProvider provider)
    {
        var prices = new List<decimal>();
        for (var request = 0; request < 3; request++)
        {
            await using var scope = provider.CreateAsyncScope();
            var catalogue = scope.ServiceProvider.GetRequiredService<IProductCatalogue>();
            prices.Add(await catalogue.GetPrice(Sku, TestContext.Current.CancellationToken));
        }

        return prices;
    }

    private ServiceProvider BuildProvider(Action<IServiceCollection>? overrides = null)
    {
        var services = new ServiceCollection().AddCatalogue(_connection);
        services.ConfigureDbContext<CatalogueDbContext>(options =>
            options.LogTo(_sql.Add, [RelationalEventId.CommandExecuted], LogLevel.Information));
        overrides?.Invoke(services);

        // validateScopes: making the decorator a singleton again would throw here instead of quietly keeping one DbContext.
        return services.BuildServiceProvider(validateScopes: true);
    }

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync();

        // Seeded through a context of its own, so the recorded SQL holds only the catalogue's lookups.
        await using var db = new CatalogueDbContext(
            new DbContextOptionsBuilder<CatalogueDbContext>().UseSqlite(_connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Products.Add(new Product(Sku, Price));
        await db.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}
