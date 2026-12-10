using System;

namespace VehicleService.Domain.vo;

// Value object: how to reach the owner of a vehicle.
// Intended violation C3: NationalIdNumber (NIK) is an attribute that identifies a person,
// so this "value object" carries something that is really an identity.
public sealed class OwnerContact : IEquatable<OwnerContact>
{
    public string NationalIdNumber { get; }
    public string OwnerName { get; }
    public string PhoneNumber { get; }

    public OwnerContact(string nationalIdNumber, string ownerName, string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(nationalIdNumber) || nationalIdNumber.Trim().Length != 16)
            throw new ArgumentException("NIK must be 16 digits.", nameof(nationalIdNumber));
        if (string.IsNullOrWhiteSpace(ownerName))
            throw new ArgumentException("Owner name is required.", nameof(ownerName));
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number is required.", nameof(phoneNumber));

        NationalIdNumber = nationalIdNumber.Trim();
        OwnerName = ownerName.Trim();
        PhoneNumber = phoneNumber.Trim();
    }

    public OwnerContact WithPhoneNumber(string phoneNumber) => new OwnerContact(NationalIdNumber, OwnerName, phoneNumber);

    public bool Equals(OwnerContact? other) =>
        other is not null && NationalIdNumber == other.NationalIdNumber &&
        OwnerName == other.OwnerName && PhoneNumber == other.PhoneNumber;

    public override bool Equals(object? obj) => Equals(obj as OwnerContact);

    public override int GetHashCode() => HashCode.Combine(NationalIdNumber, OwnerName, PhoneNumber);

    public override string ToString() => $"{OwnerName} ({PhoneNumber})";
}
