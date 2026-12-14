using System;

namespace Library.Domain;

// Value object: the author credited on a book. Immutable, compared by value.
public sealed class Author : IEquatable<Author>
{
    public string Name { get; set;}
    public DateTime BirthDate { get; set; }
    public Email? Email { get; set; }

    public Author(string name, DateTime birthDate, Email? email = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Author name is required.", nameof(name));
        Name = name.Trim();
        BirthDate = birthDate;
        Email = email;
    }

    public bool Equals(Author? other) => other is not null && Name == other.Name && BirthDate == other.BirthDate;

    public override bool Equals(object? obj) => Equals(obj as Author);

    public override int GetHashCode() => HashCode.Combine(Name, BirthDate);

    public override string ToString() => Name;
}
