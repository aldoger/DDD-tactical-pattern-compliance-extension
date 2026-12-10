using System;

namespace VehicleService.Events;

// Raised by ServiceQueue.CallNext.
public sealed class QueueTicketCalled : IDomainEvent
{
    public Guid EventId { get; }
    public Guid TicketId { get; }
    public Guid MechanicId { get; }
    public string QueueNumber { get; }
    public DateTime OccurredAt { get; }

    public QueueTicketCalled(Guid ticketId, Guid mechanicId, string queueNumber, DateTime occurredAt)
    {
        EventId = Guid.NewGuid();
        TicketId = ticketId;
        MechanicId = mechanicId;
        QueueNumber = queueNumber;
        OccurredAt = occurredAt;
    }
}
