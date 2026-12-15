using Microsoft.Extensions.DependencyInjection;

namespace CacheAside;

public static class CatalogueRegistration
{
    public static IServiceCollection AddCatalogue(this IServiceCollection services)
    {
        // In-memory HybridCache only: no IDistributedCache is registered, so there is no second level.
        services.AddHybridCache();
        services.AddSingleton<ProductStore>();
        // Singleton like the cache it uses; it holds no per-request state.
        services.AddSingleton<ProductCatalogue>();
        return services;
    }
}
