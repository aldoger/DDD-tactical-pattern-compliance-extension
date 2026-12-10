using System;

namespace VehicleService.Domain.vo;

// Value object: an Indonesian license plate, e.g. "B 1234 XYZ".
// Intended violation C4: Suffix has a public setter, so the value object is not immutable.
public sealed class LicensePlate : IEquatable<LicensePlate>
{
    public string RegionCode { get; }
    public string Number { get; }
    public string Suffix { get; set; }

    public LicensePlate(string regionCode, string number, string suffix)
    {
        if (string.IsNullOrWhiteSpace(regionCode) || regionCode.Trim().Length > 2)
            throw new ArgumentException("Region code must be 1-2 letters.", nameof(regionCode));
        if (string.IsNullOrWhiteSpace(number) || number.Trim().Length > 4)
            throw new ArgumentException("Plate number must be 1-4 digits.", nameof(number));

        RegionCode = regionCode.Trim().ToUpperInvariant();
        Number = number.Trim();
        Suffix = (suffix ?? string.Empty).Trim().ToUpperInvariant();
    }

    public static LicensePlate Parse(string plate)
    {
        if (string.IsNullOrWhiteSpace(plate))
            throw new ArgumentException("Plate cannot be empty.", nameof(plate));

        var parts = plate.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || parts.Length > 3)
            throw new FormatException($"'{plate}' is not a valid license plate.");

        return new LicensePlate(parts[0], parts[1], parts.Length == 3 ? parts[2] : string.Empty);
    }

    public bool Equals(LicensePlate? other) =>
        other is not null && RegionCode == other.RegionCode && Number == other.Number && Suffix == other.Suffix;

    public override bool Equals(object? obj) => Equals(obj as LicensePlate);

    public override int GetHashCode() => HashCode.Combine(RegionCode, Number, Suffix);

    public override string ToString() => $"{RegionCode} {Number} {Suffix}".Trim();
}
