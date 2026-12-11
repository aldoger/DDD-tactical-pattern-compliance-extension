using System;

namespace Residency.Domain.ValueObjects;

// Value object (compliant): no identity, immutable, structural equality.
public sealed class PlacementPeriod : IEquatable<PlacementPeriod>
{
    public DateTime Start { get; }
    public DateTime? End { get; }

    private PlacementPeriod(DateTime start, DateTime? end)
    {
        if (end.HasValue && end.Value < start)
            throw new ArgumentException("End date must be after start date.", nameof(end));

        Start = start.Date;
        End = end?.Date;
    }

    public static PlacementPeriod Starting(DateTime start) => new(start, null);

    public static PlacementPeriod Between(DateTime start, DateTime end) => new(start, end);

    public PlacementPeriod EndOn(DateTime end) => new(Start, end);

    public bool IsOpenEnded() => !End.HasValue;

    public bool Contains(DateTime date) =>
        date.Date >= Start && (!End.HasValue || date.Date <= End.Value);

    public bool Overlaps(PlacementPeriod other)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        var thisEnd = End ?? DateTime.MaxValue;
        var otherEnd = other.End ?? DateTime.MaxValue;
        return Start <= otherEnd && other.Start <= thisEnd;
    }

    public int LengthInDays(DateTime today) =>
        (int)((End ?? today.Date) - Start).TotalDays;

    public bool Equals(PlacementPeriod? other) =>
        other is not null && Start == other.Start && End == other.End;

    public override bool Equals(object? obj) => Equals(obj as PlacementPeriod);

    public override int GetHashCode() => HashCode.Combine(Start, End);

    public override string ToString() =>
        End.HasValue ? $"{Start:yyyy-MM-dd} - {End:yyyy-MM-dd}" : $"{Start:yyyy-MM-dd} - open";
}
