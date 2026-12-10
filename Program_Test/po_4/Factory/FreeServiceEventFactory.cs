using System;
using VehicleService.Domain;

namespace VehicleService.Factory;

// Factory for the FreeServiceEvent aggregate root.
public static class FreeServiceEventFactory
{
    public static FreeServiceEvent Create(string name, DateTime startsAt, int durationDays, int quota, int maxVehicleAgeYears)
    {
        if (durationDays <= 0) throw new ArgumentOutOfRangeException(nameof(durationDays));
        return new FreeServiceEvent(Guid.NewGuid(), name, startsAt, startsAt.AddDays(durationDays), quota, maxVehicleAgeYears);
    }
}
