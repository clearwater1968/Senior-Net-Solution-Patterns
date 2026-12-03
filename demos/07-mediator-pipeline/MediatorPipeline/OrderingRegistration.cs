using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace MediatorPipeline;

public static class OrderingRegistration
{
    public static IServiceCollection AddOrdering(this IServiceCollection services)
    {
        services.AddSingleton<OrderStore>();
        services.AddScoped<Dispatcher>();

        // PATTERN: each step is registered once as an open generic, so every request type gets it with no per-handler code.
        // Registration order is pipeline order: logging is outermost, so it also records validation failures.
        services.AddScoped(typeof(IPipelineStep<,>), typeof(LoggingStep<,>));
        services.AddScoped(typeof(IPipelineStep<,>), typeof(ValidationStep<,>));

        // One explicit line per handler and validator: no assembly scanning to hide what is registered.
        services.AddScoped<IRequestHandler<PlaceOrder, string>, PlaceOrderHandler>();
        services.AddScoped<IValidator<PlaceOrder>, PlaceOrderValidator>();
        services.AddScoped<IRequestHandler<CancelOrder, string>, CancelOrderHandler>();
        services.AddScoped<IValidator<CancelOrder>, CancelOrderValidator>();

        return services;
    }
}
