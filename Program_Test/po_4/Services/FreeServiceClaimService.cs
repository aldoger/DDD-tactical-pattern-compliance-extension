using System;
using System.Collections.Generic;
using VehicleService.Domain;

namespace VehicleService.Services;

// Domain service: applies a free service event to a vehicle's work order.
// Intended violation C10: the service keeps state between calls (counters, last claim,
// rejected vehicles) instead of being stateless.
public class FreeServiceClaimService
{
    private int _claimsProcessed;
    private DateTime? _lastClaimedAt;
    private FreeServiceEvent? _lastUsedEvent;
    private readonly List<Guid> _rejectedVehicleIds = new();

    public int ClaimsProcessed => _claimsProcessed;
    public DateTime? LastClaimedAt => _lastClaimedAt;
    public IReadOnlyList<Guid> RejectedVehicleIds => _rejectedVehicleIds;

    public bool TryClaim(FreeServiceEvent freeServiceEvent, Vehicle vehicle, WorkOrder workOrder, DateTime now)
    {
        if (freeServiceEvent is null) throw new ArgumentNullException(nameof(freeServiceEvent));
        if (vehicle is null) throw new ArgumentNullException(nameof(vehicle));
        if (workOrder is null) throw new ArgumentNullException(nameof(workOrder));
        if (workOrder.VehicleId != vehicle.Id)
            throw new InvalidOperationException("The work order belongs to another vehicle.");

        if (!freeServiceEvent.IsEligible(vehicle, now) || workOrder.IsFreeService)
        {
            _rejectedVehicleIds.Add(vehicle.Id);
            return false;
        }

        freeServiceEvent.RegisterClaim(vehicle, now);
        workOrder.ApplyFreeService(freeServiceEvent.Id);

        _claimsProcessed++;
        _lastClaimedAt = now;
        _lastUsedEvent = freeServiceEvent;
        return true;
    }

    // Reuses the event remembered from the previous call.
    public bool TryClaimWithLastEvent(Vehicle vehicle, WorkOrder workOrder, DateTime now) =>
        _lastUsedEvent is not null && TryClaim(_lastUsedEvent, vehicle, workOrder, now);

    public void Reset()
    {
        _claimsProcessed = 0;
        _lastClaimedAt = null;
        _lastUsedEvent = null;
        _rejectedVehicleIds.Clear();
    }
}
