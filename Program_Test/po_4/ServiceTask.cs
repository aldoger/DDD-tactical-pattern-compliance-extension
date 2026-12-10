using System;
using VehicleService.Domain.vo;

namespace VehicleService.Domain;

// Entity, part of the WorkOrder aggregate: one job done on the vehicle (oil change, brake check, ...).
// Intended violation C1: it has no Id.
// Intended violation C2: none of its attributes can act as its identity either,
// yet it is mutable and tracked over time like an entity.
public class ServiceTask
{
    public string Description { get; private set; }
    public Money LaborCost { get; private set; }
    public bool IsDone { get; private set; }

    internal ServiceTask(string description, Money laborCost)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        Description = description.Trim();
        LaborCost = laborCost ?? throw new ArgumentNullException(nameof(laborCost));
    }

    public void MarkDone()
    {
        if (IsDone) throw new InvalidOperationException($"Task '{Description}' is already done.");
        IsDone = true;
    }

    public void Reprice(Money laborCost)
    {
        if (IsDone) throw new InvalidOperationException("A finished task cannot be repriced.");
        LaborCost = laborCost ?? throw new ArgumentNullException(nameof(laborCost));
    }

    internal void WaiveLabor() => LaborCost = Money.Zero(LaborCost.Currency);
}
