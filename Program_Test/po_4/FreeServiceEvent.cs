using System;
using System.Collections.Generic;

namespace VehicleService.Domain;

// Aggregate root: a promotion that gives free labor to eligible vehicles for a limited period.
public class FreeServiceEvent
{
    private readonly HashSet<Guid> _claimedVehicleIds = new();

    public Guid Id { get; }
    public string Name { get; private set; }
    public DateTime StartsAt { get; }
    public DateTime EndsAt { get; private set; }
    public int Quota { get; }
    public int MaxVehicleAgeYears { get; }

    public IReadOnlyCollection<Guid> ClaimedVehicleIds => _claimedVehicleIds;

    internal FreeServiceEvent(Guid id, string name, DateTime startsAt, DateTime endsAt, int quota, int maxVehicleAgeYears)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (endsAt <= startsAt) throw new ArgumentException("The event must end after it starts.", nameof(endsAt));
        if (quota <= 0) throw new ArgumentOutOfRangeException(nameof(quota));
        if (maxVehicleAgeYears <= 0) throw new ArgumentOutOfRangeException(nameof(maxVehicleAgeYears));

        Id = id;
        Name = name.Trim();
        StartsAt = startsAt;
        EndsAt = endsAt;
        Quota = quota;
        MaxVehicleAgeYears = maxVehicleAgeYears;
    }

    public int RemainingQuota => Quota - _claimedVehicleIds.Count;

    public bool IsActive(DateTime now) => now >= StartsAt && now < EndsAt && RemainingQuota > 0;

    public bool HasClaimed(Guid vehicleId) => _claimedVehicleIds.Contains(vehicleId);

    public bool IsEligible(Vehicle vehicle, DateTime now) =>
        vehicle is not null && IsActive(now) && !HasClaimed(vehicle.Id) &&
        vehicle.Spec.AgeInYears(now) <= MaxVehicleAgeYears;

    public void RegisterClaim(Vehicle vehicle, DateTime now)
    {
        if (!IsEligible(vehicle, now))
            throw new InvalidOperationException($"Vehicle {vehicle?.Plate} is not eligible for '{Name}'.");
        _claimedVehicleIds.Add(vehicle.Id);
    }

    public void ExtendUntil(DateTime newEnd)
    {
        if (newEnd <= EndsAt) throw new ArgumentException("New end must be later than the current one.", nameof(newEnd));
        EndsAt = newEnd;
    }
}
