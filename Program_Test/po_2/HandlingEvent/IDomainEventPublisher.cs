using System.Collections.Generic;

namespace ECommerce.Domain.Events;

// Publisher side: dispatches the events collected by aggregates to their subscribers.
public interface IDomainEventPublisher
{
    void Publish(IDomainEvent domainEvent);

    void PublishAll(IEnumerable<IDomainEvent> domainEvents)
    {
        foreach (var domainEvent in domainEvents)
            Publish(domainEvent);
    }
}
