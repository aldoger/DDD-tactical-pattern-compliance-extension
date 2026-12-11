using System;

namespace Residency.Domain.Services;

// C11 test - part 2 of 2: the SAME class, but this declaration has an identity (Id)
// and mutable state changed by its methods, so it is identified as an ENTITY
// (second domain model kind). A domain service must not also be designed as another pattern.
public partial class HouseholdRegistrationService
{
    public Guid Id { get; } = Guid.NewGuid();
    public int RegisteredHouseholds { get; private set; }
    public DateTime? LastRegisteredAt { get; private set; }

    public void RecordRegistration(DateTime registeredAt)
    {
        RegisteredHouseholds++;
        LastRegisteredAt = registeredAt;
    }

    public void ResetCounter()
    {
        RegisteredHouseholds = 0;
        LastRegisteredAt = null;
    }
}
