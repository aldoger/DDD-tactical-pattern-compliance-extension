using System;

namespace VehicleService.Domain.vo;

// Value object: a spare part used in a work order.
public sealed class PartUsage : IEquatable<PartUsage>
{
    public string PartName { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }

    public PartUsage(string partName, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(partName)) throw new ArgumentException("Part name is required.", nameof(partName));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));

        PartName = partName.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
    }

    public Money Total => UnitPrice.Multiply(Quantity);

    public bool Equals(PartUsage? other) =>
        other is not null && PartName == other.PartName && Quantity == other.Quantity && UnitPrice.Equals(other.UnitPrice);

    public override bool Equals(object? obj) => Equals(obj as PartUsage);

    public override int GetHashCode() => HashCode.Combine(PartName, Quantity, UnitPrice);

    public override string ToString() => $"{Quantity}x {PartName} @ {UnitPrice}";
}
