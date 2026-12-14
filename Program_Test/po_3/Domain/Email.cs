using System;

namespace Library.Domain;

// Value object: immutable, compared by value.
public sealed class Email : IEquatable<Email>
{
    public string LocalPart { get; set;}
    public string Domain { get; set;}

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Email is required.", nameof(value));

        var parts = value.Trim().Split('@');
        if (parts.Length != 2 || parts[0].Length == 0 || !parts[1].Contains('.'))
            throw new ArgumentException($"'{value}' is not a valid email address.", nameof(value));

        LocalPart = parts[0];
        Domain = parts[1].ToLowerInvariant();
    }

    public bool Equals(Email? other) =>
        other is not null && LocalPart == other.LocalPart && Domain == other.Domain;

    public override bool Equals(object? obj) => Equals(obj as Email);

    public override int GetHashCode() => HashCode.Combine(LocalPart, Domain);

    public override string ToString() => $"{LocalPart}@{Domain}";
}
