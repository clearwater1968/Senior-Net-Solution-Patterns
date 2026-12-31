using Microsoft.Extensions.DependencyInjection;

namespace Decorator;

public static class CatalogueRegistration
{
    public static IServiceCollection AddCatalogue(this IServiceCollection services) =>
        services.AddCatalogue<InMemoryProductCatalogue>();

    // The inner catalogue is a type parameter because the decorator does not care which catalogue it wraps:
    // the app wraps the in-memory one, and a test can wrap a stand-in through this same wiring.
    public static IServiceCollection AddCatalogue<TInner>(this IServiceCollection services)
        where TInner : class, IProductCatalogue
    {
        // The inner catalogue is registered as its own type, not as IProductCatalogue,
        // so asking for the interface can only ever return the decorator.
        services.AddSingleton<TInner>();

        // Singleton: the cache lives inside the decorator, so a new instance per scope or per resolve
        // would start empty every time and every lookup would reach the inner catalogue again.
        // PATTERN: IProductCatalogue resolves to the decorator wrapped around the real catalogue, so callers get caching without either of them changing.
        services.AddSingleton<IProductCatalogue>(sp => new CachingProductCatalogue(sp.GetRequiredService<TInner>()));
        return services;
    }
}
