using System;

namespace Residency.Domain.Entities;

// Entity: one move-in / move-out record of a human in a residence.
public class ResidenceHistoryEntry
{
    public Guid Id { get; }
    public Guid HumanId { get; }
    public Guid ResidenceId { get; }
    public DateTime MovedInAt { get; }
    public DateTime? MovedOutAt { get; private set; }

    public ResidenceHistoryEntry(Guid id, Guid humanId, Guid residenceId, DateTime movedInAt)
    {
        Id = id;
        HumanId = humanId;
        ResidenceId = residenceId;
        MovedInAt = movedInAt;
    }

    public bool IsCurrent() => !MovedOutAt.HasValue;

    public void Close(DateTime movedOutAt)
    {
        if (!IsCurrent())
            throw new InvalidOperationException("History entry is already closed.");
        if (movedOutAt < MovedInAt)
            throw new ArgumentException("Move-out cannot be before move-in.", nameof(movedOutAt));

        MovedOutAt = movedOutAt;
    }
}
