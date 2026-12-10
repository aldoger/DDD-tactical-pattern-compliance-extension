using System;

namespace VehicleService.Domain;

// Aggregate root: a mechanic working in the workshop.
// Intended violation C19: CurrentTicket holds a direct reference to a QueueTicket,
// which is an internal part of the ServiceQueue aggregate, and changes it behind the root's back.
// Intended violation C23: no repository explicitly accesses this aggregate (see MechanicRepository).
public class Mechanic
{
    public Guid Id { get; }
    public string Name { get; private set; }
    public string Specialty { get; private set; }
    public bool IsAvailable { get; private set; }
    public QueueTicket? CurrentTicket { get; private set; }
    public int CompletedJobs { get; private set; }

    internal Mechanic(Guid id, string name, string specialty)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));

        Id = id;
        Name = name.Trim();
        Specialty = string.IsNullOrWhiteSpace(specialty) ? "General" : specialty.Trim();
        IsAvailable = true;
    }

    public void TakeTicket(QueueTicket ticket)
    {
        if (ticket is null) throw new ArgumentNullException(nameof(ticket));
        if (!IsAvailable) throw new InvalidOperationException($"Mechanic {Name} is already working on a ticket.");
        if (ticket.MechanicId != Id) throw new InvalidOperationException("The ticket was called for another mechanic.");

        ticket.StartService();
        CurrentTicket = ticket;
        IsAvailable = false;
    }

    public void FinishCurrentJob()
    {
        if (CurrentTicket is null) throw new InvalidOperationException($"Mechanic {Name} has no job in progress.");

        CurrentTicket.Finish();
        CurrentTicket = null;
        IsAvailable = true;
        CompletedJobs++;
    }

    public void ChangeSpecialty(string specialty)
    {
        if (string.IsNullOrWhiteSpace(specialty)) throw new ArgumentException("Specialty is required.", nameof(specialty));
        Specialty = specialty.Trim();
    }

    public void TakeBreak()
    {
        if (CurrentTicket is not null) throw new InvalidOperationException("Finish the current job first.");
        IsAvailable = false;
    }

    public void BackToWork() => IsAvailable = CurrentTicket is null;
}
