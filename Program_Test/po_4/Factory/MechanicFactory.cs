using System;
using VehicleService.Domain;

namespace VehicleService.Factory;

// Factory for the Mechanic aggregate root.
public static class MechanicFactory
{
    public static Mechanic Create(string name, string specialty) =>
        new Mechanic(Guid.NewGuid(), name, specialty);
}
