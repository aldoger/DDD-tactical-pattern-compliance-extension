using System;
using System.Collections.Generic;
using Residency.Domain.Entities;
using Residency.Domain.ValueObjects;

namespace Residency.Domain.Factories;

public class ResidenceFactory
{
    public Residence Create(string street, string city, string province,
                            string postalCode, string country, int capacity)
    {
        var address = Address.Create(street, city, province, postalCode, country);
        return new Residence(Guid.NewGuid(), address, capacity);
    }

    public Residence Create(Address address, int capacity)
        => new(Guid.NewGuid(), address, capacity);

    public Residence Reconstitute(Guid id, Address address, int capacity,
                                  IEnumerable<Guid> residentIds, Guid? headOfHouseholdId)
    {
        var residence = new Residence(id, address, capacity);

        foreach (var residentId in residentIds)
            residence.AddResident(residentId);

        if (headOfHouseholdId.HasValue)
            residence.AssignHead(headOfHouseholdId.Value);

        return residence;
    }
}
