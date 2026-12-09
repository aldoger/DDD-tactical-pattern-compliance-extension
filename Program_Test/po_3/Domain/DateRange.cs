using System;

namespace Library.Domain;

// Value object: the borrowing period of a loan.
public sealed class DateRange : IEquatable<DateRange>
{
    public DateTime Start { get; }
    public DateTime End { get; }

    public DateRange(DateTime start, DateTime end)
    {
        if (end <= start)
            throw new ArgumentException("End must be after start.", nameof(end));
        Start = start;
        End = end;
    }

    public static DateRange StartingAt(DateTime start, int days) => new DateRange(start, start.AddDays(days));

    public int LengthInDays() => (int)Math.Ceiling((End - Start).TotalDays);

    public bool Contains(DateTime moment) => moment >= Start && moment <= End;

    public DateRange ExtendBy(int days)
    {
        if (days <= 0) throw new ArgumentOutOfRangeException(nameof(days));
        return new DateRange(Start, End.AddDays(days));
    }

    public bool Equals(DateRange? other) => other is not null && Start == other.Start && End == other.End;

    public override bool Equals(object? obj) => Equals(obj as DateRange);

    public override int GetHashCode() => HashCode.Combine(Start, End);

    public override string ToString() => $"{Start:yyyy-MM-dd} .. {End:yyyy-MM-dd}";
}
