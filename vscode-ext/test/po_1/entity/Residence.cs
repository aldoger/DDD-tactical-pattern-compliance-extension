using System;
using System.Collections.Generic;
using Residency.Domain.ValueObjects;

namespace Residency.Domain.Entities;

public class Residence
{
    private readonly HashSet<Guid> _residentIds = new();

    public Guid Id { get; }
    public Address Address { get; private set; }
    public int Capacity { get; }
    public Guid? HeadOfHouseholdId { get; private set; }
    public IReadOnlyCollection<Guid> ResidentIds => _residentIds;

    public Residence(Guid id, Address address, int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");

        Id = id;
        Address = address ?? throw new ArgumentNullException(nameof(address));
        Capacity = capacity;
    }

    public int ResidentCount()
    {
        return _residentIds.Count;
    }

    public bool IsEmpty()
    {
        return _residentIds.Count == 0;
    }

    public bool IsFull()
    {
        return _residentIds.Count >= Capacity;
    }

    public bool HasResident(Guid humanId)
    {
        return _residentIds.Contains(humanId);
    }

    public bool IsHead(Guid humanId)
    {
        return HeadOfHouseholdId == humanId;
    }

    public void ChangeAddress(Address newAddress)
    {
        Address = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
    }

    public void AddResident(Guid humanId)
    {
        if (IsFull())
            throw new InvalidOperationException("Residence is full.");
        if (!_residentIds.Add(humanId))
            throw new InvalidOperationException("Human already lives in this residence.");

        HeadOfHouseholdId ??= humanId;
    }

    public void RemoveResident(Guid humanId)
    {
        if (!HasResident(humanId))
            throw new InvalidOperationException("Human does not live in this residence.");
        if (IsHead(humanId) && _residentIds.Count > 1)
            throw new InvalidOperationException("Appoint a new head of household before the current head leaves.");

        _residentIds.Remove(humanId);

        if (IsHead(humanId))
            HeadOfHouseholdId = null;
    }

    public void AssignHead(Guid humanId)
    {
        if (!HasResident(humanId))
            throw new InvalidOperationException("Head of household must be a resident.");

        HeadOfHouseholdId = humanId;
    }
}
