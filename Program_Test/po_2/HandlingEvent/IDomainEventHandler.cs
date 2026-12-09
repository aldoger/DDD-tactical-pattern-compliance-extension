namespace ECommerce.Domain.Events;

// Subscriber side: a class implementing this interface handles one kind of domain event.
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    void Handle(TEvent domainEvent);
}
