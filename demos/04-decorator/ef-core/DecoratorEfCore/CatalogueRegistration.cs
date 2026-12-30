using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace DecoratorEfCore;

public static class CatalogueRegistration
{
    // The caller owns the connection: an in-memory SQLite database lives only while it stays open.
    public static IServiceCollection AddCatalogue(this IServiceCollection services, DbConnection connection)
    {
        // Scoped by default: one DbContext per request.
        services.AddDbContext<CatalogueDbContext>(options => options.UseSqlite(connection));

        // Singleton: the one long-lived part, so a price cached by one request is there for the next.
        services.AddMemoryCache();

        // Scoped, because it holds the scoped DbContext. Registered as its own type,
        // so asking for the interface can only ever return the decorator.
        services.AddScoped<EfProductCatalogue>();

        // Scoped as well: a singleton decorator would hold on to one catalogue, and its DbContext, for the app's whole life.
        // PATTERN: IProductCatalogue resolves to the decorator wrapped around the real catalogue, so callers get caching without either of them changing.
        services.AddScoped<IProductCatalogue>(sp => new CachingProductCatalogue(
            sp.GetRequiredService<EfProductCatalogue>(),
            sp.GetRequiredService<IMemoryCache>()));
        return services;
    }
}
