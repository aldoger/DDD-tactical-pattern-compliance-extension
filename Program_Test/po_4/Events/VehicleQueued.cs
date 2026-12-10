using System;

namespace VehicleService.Events;

// Raised by ServiceQueue.EnqueueVehicle.
public sealed class VehicleQueued : IDomainEvent
{
    public Guid EventId { get; }
    public Guid TicketId { get; }
    public Guid VehicleId { get; }
    public string QueueNumber { get; }
    public DateTime OccurredAt { get; }

    public VehicleQueued(Guid ticketId, Guid vehicleId, string queueNumber, DateTime occurredAt)
    {
        EventId = Guid.NewGuid();
        TicketId = ticketId;
        VehicleId = vehicleId;
        QueueNumber = queueNumber;
        OccurredAt = occurredAt;
    }
}
