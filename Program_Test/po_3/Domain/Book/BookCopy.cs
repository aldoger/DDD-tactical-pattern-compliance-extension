using System;

namespace Library.Domain;

public enum CopyStatus
{
    Available,
    Borrowed,
    Lost
}

public enum CopyCondition
{
    New,
    Good,
    Worn,
    Damaged
}

// Entity, part of the Book aggregate: one physical copy of a title on the shelf.
// It has its own lifecycle (available -> borrowed -> available / lost) and mutable state.
// Intended violation C1: the entity has no identity attribute, so two copies of the same
// book in the same condition and status cannot be told apart.
public class BookCopy
{
    public string ShelfLocation { get; private set; }
    public CopyCondition Condition { get; private set; }
    public CopyStatus Status { get; private set; }
    public DateTime AcquiredAt { get; }
    public int TimesBorrowed { get; private set; }

    public BookCopy(string shelfLocation, CopyCondition condition, DateTime acquiredAt)
    {
        if (string.IsNullOrWhiteSpace(shelfLocation))
            throw new ArgumentException("Shelf location is required.", nameof(shelfLocation));

        ShelfLocation = shelfLocation.Trim();
        Condition = condition;
        Status = CopyStatus.Available;
        AcquiredAt = acquiredAt;
    }

    public bool IsAvailable() => Status == CopyStatus.Available && Condition != CopyCondition.Damaged;

    public bool IsBorrowed() => Status == CopyStatus.Borrowed;

    public void CheckOut()
    {
        if (!IsAvailable())
            throw new InvalidOperationException($"Copy at {ShelfLocation} is not available.");
        Status = CopyStatus.Borrowed;
        TimesBorrowed++;
    }

    public void CheckIn(CopyCondition conditionOnReturn)
    {
        if (!IsBorrowed())
            throw new InvalidOperationException($"Copy at {ShelfLocation} is not borrowed.");
        if (conditionOnReturn < Condition)
            throw new InvalidOperationException("A returned copy cannot be in better condition than when it left.");
        Condition = conditionOnReturn;
        Status = CopyStatus.Available;
    }

    public void MarkLost()
    {
        Status = CopyStatus.Lost;
    }

    public void MoveTo(string shelfLocation)
    {
        if (string.IsNullOrWhiteSpace(shelfLocation))
            throw new ArgumentException("Shelf location is required.", nameof(shelfLocation));
        ShelfLocation = shelfLocation.Trim();
    }
}
