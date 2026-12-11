using System;
using Residency.Domain.Entities;

namespace Residency.Domain.Services;

// C11 test - part 1 of 2: this declaration is identified as a DOMAIN SERVICE
// (stateless, "Service" name, domain types in its parameters).
// Part 2 (HouseholdRegistrationService.Entity.cs) gives the same class an identity
// and mutable state, so it is also identified as an ENTITY -> C11 violation.
public partial class HouseholdRegistrationService
{
    public void RegisterHousehold(Human head, Residence residence)
    {
        if (head is null) throw new ArgumentNullException(nameof(head));
        if (residence is null) throw new ArgumentNullException(nameof(residence));
        if (!head.IsAdult())
            throw new InvalidOperationException("Head of household must be an adult.");
        if (!residence.IsEmpty())
            throw new InvalidOperationException("A new household needs an empty residence.");

        residence.AddResident(head.Id);
        residence.AssignHead(head.Id);
        head.AssignResidence(residence.Id);
    }

    public void AddMember(Human member, Residence residence)
    {
        if (member is null) throw new ArgumentNullException(nameof(member));
        if (residence is null) throw new ArgumentNullException(nameof(residence));
        if (residence.IsEmpty())
            throw new InvalidOperationException("Register the household head first.");

        residence.AddResident(member.Id);
        member.AssignResidence(residence.Id);
    }

    public void HandOverHead(Human newHead, Residence residence)
    {
        if (!newHead.IsAdult())
            throw new InvalidOperationException("Head of household must be an adult.");

        residence.AssignHead(newHead.Id);
    }
}
