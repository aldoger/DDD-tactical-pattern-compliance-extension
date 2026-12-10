using System;
using System.Collections.Generic;
using VehicleService.Domain;
using VehicleService.Domain.vo;

namespace VehicleService.Factory;

// Factory for the WorkOrder aggregate root; the tasks are created together with the order.
public static class WorkOrderFactory
{
    public static WorkOrder Create(Guid vehicleId, Guid mechanicId, Guid queueTicketId,
        IEnumerable<(string Description, decimal LaborCost)> tasks, DateTime now)
    {
        if (tasks is null) throw new ArgumentNullException(nameof(tasks));

        var order = new WorkOrder(Guid.NewGuid(), vehicleId, mechanicId, queueTicketId, now);
        foreach (var (description, laborCost) in tasks)
            order.AddTask(description, Money.Idr(laborCost));

        if (order.Tasks.Count == 0)
            throw new InvalidOperationException("A work order needs at least one task.");
        return order;
    }
}
