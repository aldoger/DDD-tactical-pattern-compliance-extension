using System;

namespace VehicleService.Events;

// Marker for every domain event raised by an aggregate.
public interface IDomainEvent
{
    Guid EventId { get; }
}
