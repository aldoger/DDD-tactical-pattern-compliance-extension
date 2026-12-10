using System;
using System.Collections.Generic;
using VehicleService.Domain;
using VehicleService.Factory;
using VehicleService.Infrastructure.Repository;

namespace VehicleService.Services;

// Domain service: puts vehicles in the day's queue and hands the next ticket to a free mechanic.
public class QueueDispatchService
{
    private readonly ServiceQueueRepository _queues;
    private readonly VehicleRepository _vehicles;
    private readonly MechanicRepository _mechanics;
    private readonly WorkOrderRepository _workOrders;
    private readonly ServiceQueueFactory _queueFactory;

    public QueueDispatchService(ServiceQueueRepository queues, VehicleRepository vehicles,
        MechanicRepository mechanics, WorkOrderRepository workOrders, ServiceQueueFactory queueFactory)
    {
        _queues = queues;
        _vehicles = vehicles;
        _mechanics = mechanics;
        _workOrders = workOrders;
        _queueFactory = queueFactory;
    }

    public QueueTicket RegisterVehicle(Guid vehicleId, DateTime now)
    {
        var vehicle = _vehicles.GetById(vehicleId)
            ?? throw new KeyNotFoundException($"Vehicle {vehicleId} not found.");

        var today = DateOnly.FromDateTime(now);
        // Intended violation C22: the aggregate root is created directly instead of through a factory.
        var queue = _queues.GetByDate(today) ?? new ServiceQueue(today, _queueFactory);

        var ticket = queue.EnqueueVehicle(vehicle, now);
        _queues.Save(queue);
        return ticket;
    }

    public WorkOrder? DispatchNext(Guid mechanicId, IEnumerable<(string Description, decimal LaborCost)> tasks, DateTime now)
    {
        var mechanic = _mechanics.FindById(mechanicId) as Mechanic
            ?? throw new KeyNotFoundException($"Mechanic {mechanicId} not found.");
        var queue = _queues.GetByDate(DateOnly.FromDateTime(now));
        if (queue is null) return null;

        var ticket = queue.CallNext(mechanic, now);
        if (ticket is null) return null;

        mechanic.TakeTicket(ticket);
        var workOrder = WorkOrderFactory.Create(ticket.VehicleId, mechanic.Id, ticket.Id, tasks, now);

        _workOrders.Add(workOrder);
        _mechanics.Save(mechanic.Id, mechanic);
        _queues.Save(queue);
        return workOrder;
    }

    public void FinishJob(Guid workOrderId, DateTime now)
    {
        var workOrder = _workOrders.GetById(workOrderId)
            ?? throw new KeyNotFoundException($"Work order {workOrderId} not found.");
        var mechanic = _mechanics.FindById(workOrder.MechanicId) as Mechanic
            ?? throw new KeyNotFoundException($"Mechanic {workOrder.MechanicId} not found.");
        var vehicle = _vehicles.GetById(workOrder.VehicleId)
            ?? throw new KeyNotFoundException($"Vehicle {workOrder.VehicleId} not found.");

        workOrder.Complete(now);
        mechanic.FinishCurrentJob();
        vehicle.RecordService(now);

        _workOrders.Update(workOrder);
        _mechanics.Save(mechanic.Id, mechanic);
        _vehicles.Update(vehicle);
    }
}
