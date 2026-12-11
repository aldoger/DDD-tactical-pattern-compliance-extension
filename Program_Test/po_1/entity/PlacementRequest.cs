using System;
using Residency.Domain.ValueObjects;

namespace Residency.Domain.Entities;

public enum PlacementStatus
{
    Pending,
    Approved,
    Rejected,
    Cancelled
}

// Entity: a request to place a human into a residence for a given period.
public class PlacementRequest
{
    public Guid Id { get; }
    public Guid HumanId { get; }
    public Guid ResidenceId { get; }
    public PlacementPeriod Period { get; private set; }
    public PlacementStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime RequestedAt { get; }
    public DateTime? DecidedAt { get; private set; }

    public PlacementRequest(Guid id, Guid humanId, Guid residenceId, PlacementPeriod period, DateTime requestedAt)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (humanId == Guid.Empty) throw new ArgumentException("Human is required.", nameof(humanId));
        if (residenceId == Guid.Empty) throw new ArgumentException("Residence is required.", nameof(residenceId));

        Id = id;
        HumanId = humanId;
        ResidenceId = residenceId;
        Period = period ?? throw new ArgumentNullException(nameof(period));
        Status = PlacementStatus.Pending;
        RequestedAt = requestedAt;
    }

    public bool IsPending() => Status == PlacementStatus.Pending;

    public bool IsApproved() => Status == PlacementStatus.Approved;

    public void Approve(DateTime decidedAt)
    {
        EnsurePending();
        Status = PlacementStatus.Approved;
        DecidedAt = decidedAt;
    }

    public void Reject(string reason, DateTime decidedAt)
    {
        EnsurePending();
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A rejection reason is required.", nameof(reason));

        Status = PlacementStatus.Rejected;
        RejectionReason = reason.Trim();
        DecidedAt = decidedAt;
    }

    public void Cancel(DateTime decidedAt)
    {
        EnsurePending();
        Status = PlacementStatus.Cancelled;
        DecidedAt = decidedAt;
    }

    public void Reschedule(PlacementPeriod newPeriod)
    {
        EnsurePending();
        Period = newPeriod ?? throw new ArgumentNullException(nameof(newPeriod));
    }

    private void EnsurePending()
    {
        if (!IsPending())
            throw new InvalidOperationException($"Placement request is already {Status}.");
    }
}
