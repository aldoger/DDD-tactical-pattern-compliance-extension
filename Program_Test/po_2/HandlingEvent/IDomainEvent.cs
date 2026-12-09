using System;

namespace ECommerce.Domain.Events;

// Marker for every domain event raised by an aggregate.
public interface IDomainEvent
{
    Guid Id { get; }
}
