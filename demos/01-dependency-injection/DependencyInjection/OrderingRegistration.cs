using Microsoft.Extensions.DependencyInjection;

namespace DependencyInjection;

public static class OrderingRegistration
{
    public static IServiceCollection AddOrdering(this IServiceCollection services)
    {
        // PATTERN: scoped, one unit of work per request, so no request sees another request's pending orders.
        services.AddScoped<OrderingUnitOfWork>();
        // PATTERN: scoped too, because a service may not live longer than what it holds. As a singleton it would capture the first scope's unit of work.
        services.AddScoped<OrderPlacementService>();
        return services;
    }
}
