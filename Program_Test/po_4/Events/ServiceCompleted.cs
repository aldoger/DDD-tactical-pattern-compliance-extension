using System;

namespace VehicleService.Events;

// Raised by WorkOrder.Complete.
// Intended violation C7: the event does not record when it happened (no date/time attribute).
public sealed class ServiceCompleted : IDomainEvent
{
    public Guid EventId { get; }
    public Guid WorkOrderId { get; }
    public Guid VehicleId { get; }
    public Guid MechanicId { get; }
    public decimal TotalAmount { get; }
    public bool WasFreeService { get; }

    public ServiceCompleted(Guid workOrderId, Guid vehicleId, Guid mechanicId, decimal totalAmount, bool wasFreeService)
    {
        EventId = Guid.NewGuid();
        WorkOrderId = workOrderId;
        VehicleId = vehicleId;
        MechanicId = mechanicId;
        TotalAmount = totalAmount;
        WasFreeService = wasFreeService;
    }
}
