using System;
using System.Collections.Generic;
using System.Linq;
using VehicleService.Domain;

namespace VehicleService.Infrastructure.Repository;

public class WorkOrderRepository
{
    private readonly Dictionary<Guid, WorkOrder> _store = new();

    public WorkOrder? GetById(Guid id) => _store.TryGetValue(id, out var order) ? order : null;

    public IReadOnlyList<WorkOrder> GetByVehicle(Guid vehicleId) =>
        _store.Values.Where(o => o.VehicleId == vehicleId).OrderBy(o => o.OpenedAt).ToList();

    public WorkOrder? GetOpenByMechanic(Guid mechanicId) =>
        _store.Values.FirstOrDefault(o => o.MechanicId == mechanicId && o.Status == WorkOrderStatus.Open);

    public void Add(WorkOrder order)
    {
        if (_store.ContainsKey(order.Id))
            throw new InvalidOperationException($"Work order {order.Id} already exists.");
        _store[order.Id] = order;
    }

    public void Update(WorkOrder order)
    {
        if (!_store.ContainsKey(order.Id))
            throw new KeyNotFoundException($"Work order {order.Id} not found.");
        _store[order.Id] = order;
    }
}
