using System;

namespace ECommerce.Domain;

// Value object: no identity, immutable; "changing" an address returns a new instance.
public sealed class Address : IEquatable<Address>
{
    public string Town { get; }
    public string Street { get; }
    public string District { get; }
    public int PostCode { get; }

    public Address(string town, string street, string district, int postCode)
    {
        if (string.IsNullOrWhiteSpace(town))
            throw new ArgumentException("Town is required.", nameof(town));
        if (string.IsNullOrWhiteSpace(street))
            throw new ArgumentException("Street is required.", nameof(street));
        if (string.IsNullOrWhiteSpace(district))
            throw new ArgumentException("District is required.", nameof(district));
        if (postCode <= 0)
            throw new ArgumentOutOfRangeException(nameof(postCode), "Post code must be positive.");

        Town = town.Trim();
        Street = street.Trim();
        District = district.Trim();
        PostCode = postCode;
    }

    public Address WithTown(string town) => new Address(town, Street, District, PostCode);

    public Address WithStreet(string street) => new Address(Town, street, District, PostCode);

    public Address WithDistrict(string district) => new Address(Town, Street, district, PostCode);

    public Address WithPostCode(int postCode) => new Address(Town, Street, District, postCode);

    public bool IsInTown(string town) =>
        string.Equals(Town, town?.Trim(), StringComparison.OrdinalIgnoreCase);

    public bool Equals(Address? other) =>
        other is not null &&
        Town == other.Town &&
        Street == other.Street &&
        District == other.District &&
        PostCode == other.PostCode;

    public override bool Equals(object? obj) => Equals(obj as Address);

    public override int GetHashCode() => HashCode.Combine(Town, Street, District, PostCode);

    public static bool operator ==(Address? left, Address? right) => Equals(left, right);
    public static bool operator !=(Address? left, Address? right) => !Equals(left, right);

    public override string ToString() => $"{Street}, {District}, {Town} {PostCode}";
}
