namespace DomainEvents;

// A marker: something that happened inside the model, handled in-process, in the same unit of work.
public interface IDomainEvent;

// Past tense, because it already happened. It carries what handlers need, so they don't reload the order.
public sealed record OrderPlaced(Guid OrderId, IReadOnlyList<OrderLine> Lines) : IDomainEvent;

// The dispatcher only knows an event as IDomainEvent, so it calls this untyped Handle.
public interface IDomainEventHandler
{
    Task Handle(IDomainEvent domainEvent, CancellationToken ct);
}

public interface IDomainEventHandler<in TEvent> : IDomainEventHandler where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken ct);

    // Bridges the untyped call to the typed one, so each handler writes only the typed Handle.
    Task IDomainEventHandler.Handle(IDomainEvent domainEvent, CancellationToken ct) => Handle((TEvent)domainEvent, ct);
}
