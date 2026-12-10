using System;
using VehicleService.Domain.vo;

namespace VehicleService.Domain;

public enum QueueTicketStatus
{
    Waiting,
    Called,
    InService,
    Done,
    Cancelled
}

// Entity, part of the ServiceQueue aggregate.
public class QueueTicket
{
    public Guid Id { get; }
    public Guid VehicleId { get; }
    public QueueNumber Number { get; }
    public QueueTicketStatus Status { get; private set; }
    public DateTime IssuedAt { get; }
    public DateTime? CalledAt { get; private set; }
    public Guid? MechanicId { get; private set; }

    internal QueueTicket(Guid id, Guid vehicleId, QueueNumber number, DateTime issuedAt)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (vehicleId == Guid.Empty) throw new ArgumentException("Vehicle id is required.", nameof(vehicleId));

        Id = id;
        VehicleId = vehicleId;
        Number = number ?? throw new ArgumentNullException(nameof(number));
        IssuedAt = issuedAt;
        Status = QueueTicketStatus.Waiting;
    }

    public bool IsWaiting => Status == QueueTicketStatus.Waiting;

    internal void Call(Guid mechanicId, DateTime now)
    {
        if (Status != QueueTicketStatus.Waiting)
            throw new InvalidOperationException($"Ticket {Number} is not waiting.");
        MechanicId = mechanicId;
        CalledAt = now;
        Status = QueueTicketStatus.Called;
    }

    public void StartService()
    {
        if (Status != QueueTicketStatus.Called)
            throw new InvalidOperationException($"Ticket {Number} has not been called yet.");
        Status = QueueTicketStatus.InService;
    }

    public void Finish()
    {
        if (Status != QueueTicketStatus.InService)
            throw new InvalidOperationException($"Ticket {Number} is not in service.");
        Status = QueueTicketStatus.Done;
    }

    internal void Cancel()
    {
        if (Status is QueueTicketStatus.Done or QueueTicketStatus.Cancelled)
            throw new InvalidOperationException($"Ticket {Number} is already closed.");
        Status = QueueTicketStatus.Cancelled;
    }
}
