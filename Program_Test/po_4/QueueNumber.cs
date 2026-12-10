using System;

namespace VehicleService.Domain.vo;

// Value object: the number printed on a queue ticket, e.g. "A-007".
public sealed class QueueNumber : IEquatable<QueueNumber>
{
    public string Prefix { get; }
    public uint Number { get; }

    public QueueNumber(string prefix, uint number)
    {
        if (string.IsNullOrWhiteSpace(prefix)) throw new ArgumentException("Prefix is required.", nameof(prefix));
        if (number == 0) throw new ArgumentOutOfRangeException(nameof(number), "Queue numbers start at 1.");

        Prefix = prefix.Trim().ToUpperInvariant();
        Number = number;
    }

    public QueueNumber Next() => new QueueNumber(Prefix, Number + 1);

    public bool Equals(QueueNumber? other) =>
        other is not null && Prefix == other.Prefix && Number == other.Number;

    public override bool Equals(object? obj) => Equals(obj as QueueNumber);

    public override int GetHashCode() => HashCode.Combine(Prefix, Number);

    public override string ToString() => $"{Prefix}-{Number:000}";
}
