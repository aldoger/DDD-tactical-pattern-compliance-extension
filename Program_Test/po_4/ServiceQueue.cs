using System;
using System.Collections.Generic;
using System.Linq;
using VehicleService.Domain.vo;
using VehicleService.Events;
using VehicleService.Factory;

namespace VehicleService.Domain;

// Aggregate root: the workshop queue of one day. Parts: QueueTicket, QueueNumber.
// Intended violation C18: it is written like a domain service - no identity of its own,
// an injected collaborator (the factory) and operations that act on other aggregates
// (Vehicle, Mechanic) - instead of being designed as an entity.
// Intended violation C22: it is not created by ServiceQueueFactory (see QueueDispatchService).
public class ServiceQueue
{
    private const string TicketPrefix = "A";

    private readonly ServiceQueueFactory _factory;
    private readonly List<QueueTicket> _tickets = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    public DateOnly ServiceDate { get; }
    public IReadOnlyList<QueueTicket> Tickets => _tickets;
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public ServiceQueue(DateOnly serviceDate, ServiceQueueFactory factory)
    {
        ServiceDate = serviceDate;
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public QueueTicket EnqueueVehicle(Vehicle vehicle, DateTime now)
    {
        if (vehicle is null) throw new ArgumentNullException(nameof(vehicle));
        if (DateOnly.FromDateTime(now) != ServiceDate)
            throw new InvalidOperationException("Vehicles can only be queued on the queue's own day.");
        if (_tickets.Any(t => t.VehicleId == vehicle.Id && t.Status is QueueTicketStatus.Waiting or QueueTicketStatus.Called or QueueTicketStatus.InService))
            throw new InvalidOperationException($"Vehicle {vehicle.Plate} is already in the queue.");

        var number = _tickets.Count == 0
            ? (QueueNumber)_factory.Create("number", TicketPrefix, 1u)
            : _tickets[^1].Number.Next();
        var ticket = (QueueTicket)_factory.Create("ticket", vehicle.Id, number, now);

        _tickets.Add(ticket);
        _domainEvents.Add(new VehicleQueued(ticket.Id, vehicle.Id, number.ToString(), now));
        return ticket;
    }

    public QueueTicket? CallNext(Mechanic mechanic, DateTime now)
    {
        if (mechanic is null) throw new ArgumentNullException(nameof(mechanic));
        if (!mechanic.IsAvailable)
            throw new InvalidOperationException($"Mechanic {mechanic.Name} is busy.");

        var next = _tickets.FirstOrDefault(t => t.IsWaiting);
        if (next is null) return null;

        next.Call(mechanic.Id, now);
        _domainEvents.Add(new QueueTicketCalled(next.Id, mechanic.Id, next.Number.ToString(), now));
        return next;
    }

    public void CancelTicket(Guid ticketId)
    {
        var ticket = _tickets.FirstOrDefault(t => t.Id == ticketId)
            ?? throw new KeyNotFoundException($"Ticket {ticketId} not found.");
        ticket.Cancel();
    }

    public int CountWaiting() => _tickets.Count(t => t.IsWaiting);

    // 1-based position among waiting tickets, 0 when the vehicle is not waiting.
    public int PositionOf(Guid vehicleId)
    {
        var waiting = _tickets.Where(t => t.IsWaiting).ToList();
        var index = waiting.FindIndex(t => t.VehicleId == vehicleId);
        return index < 0 ? 0 : index + 1;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
