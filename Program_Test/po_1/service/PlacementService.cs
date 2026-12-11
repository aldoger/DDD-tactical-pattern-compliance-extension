using System;
using System.Collections.Generic;
using System.Linq;
using Residency.Domain.Entities;
using Residency.Domain.ValueObjects;

namespace Residency.Domain.Services;

// Domain service (compliant): stateless (C10) and designed only as a domain service (C11).
public class PlacementService
{
    public bool CanPlace(Human human, Residence residence)
    {
        if (human is null) throw new ArgumentNullException(nameof(human));
        if (residence is null) throw new ArgumentNullException(nameof(residence));

        if (human.HasResidence()) return false;
        if (residence.IsFull()) return false;
        if (residence.IsEmpty() && !human.IsAdult()) return false;
        return true;
    }

    public Residence? FindSuitableResidence(Human human, IEnumerable<Residence> candidates, Address preferredArea)
    {
        if (candidates is null) throw new ArgumentNullException(nameof(candidates));

        return candidates
            .Where(r => CanPlace(human, r))
            .OrderByDescending(r => preferredArea is not null && r.Address.IsInCity(preferredArea.City))
            .ThenBy(r => r.ResidentCount())
            .FirstOrDefault();
    }

    public void Approve(PlacementRequest request, Human human, Residence residence, DateTime now)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.HumanId != human.Id || request.ResidenceId != residence.Id)
            throw new InvalidOperationException("Request does not match the given human and residence.");
        if (!request.Period.Contains(now))
            throw new InvalidOperationException("Placement period has not started or has already ended.");

        if (!CanPlace(human, residence))
        {
            request.Reject("Residence cannot accept this human.", now);
            return;
        }

        residence.AddResident(human.Id);
        human.AssignResidence(residence.Id);
        request.Approve(now);
    }

    public void RejectConflicting(IEnumerable<PlacementRequest> pending, PlacementRequest approved, DateTime now)
    {
        foreach (var other in pending.Where(p => p.Id != approved.Id && p.HumanId == approved.HumanId))
        {
            if (other.Period.Overlaps(approved.Period))
                other.Reject("Human was placed elsewhere for an overlapping period.", now);
        }
    }
}
