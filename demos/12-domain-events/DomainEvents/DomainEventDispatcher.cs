using Microsoft.Extensions.DependencyInjection;

namespace DomainEvents;

// Hand-rolled, no MediatR. Registered as scoped, so `services` is the caller's scope:
// handlers resolved here get the same OrderingDbContext that is being saved.
public sealed class DomainEventDispatcher(IServiceProvider services)
{
    public async Task Dispatch(IDomainEvent domainEvent, CancellationToken ct)
    {
        // The event's runtime type picks the handlers: OrderPlaced -> IDomainEventHandler<OrderPlaced>.
        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
        foreach (var handler in services.GetServices(handlerType).Cast<IDomainEventHandler>())
            await handler.Handle(domainEvent, ct);
    }
}
