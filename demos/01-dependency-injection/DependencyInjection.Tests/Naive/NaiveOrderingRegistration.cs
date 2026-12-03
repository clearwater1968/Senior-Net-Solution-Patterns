using Microsoft.Extensions.DependencyInjection;

namespace DependencyInjection.Tests.Naive;

// The obvious registration: "the service has no state of its own, so one instance is enough."
// But it holds a scoped OrderingUnitOfWork, so the singleton captures the first scope's
// unit of work and every later request shares it (a captive dependency).
public static class NaiveOrderingRegistration
{
    public static IServiceCollection AddNaiveOrdering(this IServiceCollection services)
    {
        services.AddScoped<OrderingUnitOfWork>();
        services.AddSingleton<OrderPlacementService>();
        return services;
    }
}
