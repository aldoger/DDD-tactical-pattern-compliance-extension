using System;

namespace Library.Domain;

// Value object: the postal address of a library member.
// Intended violation C3: AddressId is an identity-like attribute on a value object.
public sealed class Address : IEquatable<Address>
{
    public Guid AddressId { get; }
    public string Street { get; }
    public string City { get; }
    public string PostalCode { get; }
    public string Country { get; }

    public Address(string street, string city, string postalCode, string country)
    {
        if (string.IsNullOrWhiteSpace(street)) throw new ArgumentException("Street is required.", nameof(street));
        if (string.IsNullOrWhiteSpace(city)) throw new ArgumentException("City is required.", nameof(city));
        if (string.IsNullOrWhiteSpace(postalCode)) throw new ArgumentException("Postal code is required.", nameof(postalCode));
        if (string.IsNullOrWhiteSpace(country)) throw new ArgumentException("Country is required.", nameof(country));

        AddressId = Guid.NewGuid();
        Street = street.Trim();
        City = city.Trim();
        PostalCode = postalCode.Trim();
        Country = country.Trim();
    }

    public bool Equals(Address? other) =>
        other is not null &&
        Street == other.Street && City == other.City &&
        PostalCode == other.PostalCode && Country == other.Country;

    public override bool Equals(object? obj) => Equals(obj as Address);

    public override int GetHashCode() => HashCode.Combine(Street, City, PostalCode, Country);

    public override string ToString() => $"{Street}, {City} {PostalCode}, {Country}";
}
