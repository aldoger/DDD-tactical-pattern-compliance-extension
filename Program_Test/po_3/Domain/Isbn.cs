using System;
using System.Linq;

namespace Library.Domain;

// Value object: the International Standard Book Number of a title.
// Intended violation C4: Value has a public setter and Normalize() mutates it in place.
public class ISBN : IEquatable<ISBN>
{
    public string Value { get; set; }

    public ISBN(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("ISBN is required.", nameof(value));

        var digits = new string(value.Where(c => char.IsDigit(c) || c == 'X').ToArray());
        if (digits.Length != 10 && digits.Length != 13)
            throw new ArgumentException($"'{value}' is not a valid ISBN-10 or ISBN-13.", nameof(value));

        Value = value;
    }

    public bool IsIsbn13() => Digits().Length == 13;

    // mutates the value object instead of returning a new one
    public void Normalize()
    {
        Value = Digits();
    }

    private string Digits() => new string(Value.Where(c => char.IsDigit(c) || c == 'X').ToArray());

    public bool Equals(ISBN? other) => other is not null && Digits() == other.Digits();

    public override bool Equals(object? obj) => Equals(obj as ISBN);

    public override int GetHashCode() => Digits().GetHashCode();

    public override string ToString() => Value;
}
