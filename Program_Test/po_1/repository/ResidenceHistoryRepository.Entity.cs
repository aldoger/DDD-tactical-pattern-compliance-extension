using System;

namespace Residency.Domain.Repositories;

// C14 test - part 2 of 2: the SAME class, but this declaration has an identity (Id)
// and mutable state changed by its methods, so it is identified as an ENTITY
// (second domain model kind). A repository must not also be designed as another pattern.
public partial class ResidenceHistoryRepository
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; private set; } = "residence-history";
    public bool IsArchived { get; private set; }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
    }

    public void Archive()
    {
        IsArchived = true;
    }
}
