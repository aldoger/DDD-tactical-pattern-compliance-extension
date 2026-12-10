using System;
using System.Collections.Generic;
using System.Linq;
using VehicleService.Domain.vo;
using VehicleService.Events;

namespace VehicleService.Domain;

public enum WorkOrderStatus
{
    Open,
    Completed,
    Cancelled
}

// Aggregate root: the work done on a vehicle for one queue ticket. Parts: ServiceTask, PartUsage, Money.
public class WorkOrder
{
    private const string Currency = "IDR";

    private readonly List<ServiceTask> _tasks = new();
    private readonly List<PartUsage> _parts = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; }
    public Guid VehicleId { get; }
    public Guid MechanicId { get; }
    public Guid QueueTicketId { get; }
    public WorkOrderStatus Status { get; private set; }
    public DateTime OpenedAt { get; }
    public DateTime? CompletedAt { get; private set; }
    public Guid? FreeServiceEventId { get; private set; }

    public IReadOnlyList<ServiceTask> Tasks => _tasks;
    public IReadOnlyList<PartUsage> Parts => _parts;
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    internal WorkOrder(Guid id, Guid vehicleId, Guid mechanicId, Guid queueTicketId, DateTime openedAt)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));

        Id = id;
        VehicleId = vehicleId;
        MechanicId = mechanicId;
        QueueTicketId = queueTicketId;
        OpenedAt = openedAt;
        Status = WorkOrderStatus.Open;
    }

    public bool IsFreeService => FreeServiceEventId is not null;

    public Money LaborTotal => _tasks.Aggregate(Money.Zero(Currency), (sum, t) => sum.Add(t.LaborCost));

    public Money PartsTotal => _parts.Aggregate(Money.Zero(Currency), (sum, p) => sum.Add(p.Total));

    public Money Total => LaborTotal.Add(PartsTotal);

    public void AddTask(string description, Money laborCost)
    {
        EnsureOpen();
        var task = new ServiceTask(description, laborCost);
        if (IsFreeService) task.WaiveLabor();
        _tasks.Add(task);
    }

    public void CompleteTask(int index)
    {
        EnsureOpen();
        if (index < 0 || index >= _tasks.Count) throw new ArgumentOutOfRangeException(nameof(index));
        _tasks[index].MarkDone();
    }

    public void AddPart(PartUsage part)
    {
        EnsureOpen();
        _parts.Add(part ?? throw new ArgumentNullException(nameof(part)));
    }

    // Free service events waive the labor cost; parts are still charged.
    public void ApplyFreeService(Guid freeServiceEventId)
    {
        EnsureOpen();
        if (IsFreeService) throw new InvalidOperationException("A free service is already applied.");

        FreeServiceEventId = freeServiceEventId;
        foreach (var task in _tasks)
            task.WaiveLabor();
    }

    public void Complete(DateTime now)
    {
        EnsureOpen();
        if (_tasks.Count == 0) throw new InvalidOperationException("A work order needs at least one task.");
        if (_tasks.Any(t => !t.IsDone)) throw new InvalidOperationException("All tasks must be done first.");

        Status = WorkOrderStatus.Completed;
        CompletedAt = now;
        _domainEvents.Add(new ServiceCompleted(Id, VehicleId, MechanicId, Total.Amount, IsFreeService));
    }

    public void Cancel()
    {
        EnsureOpen();
        Status = WorkOrderStatus.Cancelled;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();

    private void EnsureOpen()
    {
        if (Status != WorkOrderStatus.Open)
            throw new InvalidOperationException($"Work order {Id} is {Status}.");
    }
}
