using System;

namespace VehicleService.Domain.vo;

// Value object: the technical description of a vehicle.
public sealed class VehicleSpec : IEquatable<VehicleSpec>
{
    public string Brand { get; }
    public string Model { get; }
    public int ProductionYear { get; }
    public int EngineCapacityCc { get; }

    public VehicleSpec(string brand, string model, int productionYear, int engineCapacityCc)
    {
        if (string.IsNullOrWhiteSpace(brand)) throw new ArgumentException("Brand is required.", nameof(brand));
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("Model is required.", nameof(model));
        if (productionYear < 1950) throw new ArgumentOutOfRangeException(nameof(productionYear));
        if (engineCapacityCc <= 0) throw new ArgumentOutOfRangeException(nameof(engineCapacityCc));

        Brand = brand.Trim();
        Model = model.Trim();
        ProductionYear = productionYear;
        EngineCapacityCc = engineCapacityCc;
    }

    public int AgeInYears(DateTime now) => Math.Max(0, now.Year - ProductionYear);

    public bool Equals(VehicleSpec? other) =>
        other is not null && Brand == other.Brand && Model == other.Model &&
        ProductionYear == other.ProductionYear && EngineCapacityCc == other.EngineCapacityCc;

    public override bool Equals(object? obj) => Equals(obj as VehicleSpec);

    public override int GetHashCode() => HashCode.Combine(Brand, Model, ProductionYear, EngineCapacityCc);

    public override string ToString() => $"{Brand} {Model} ({ProductionYear}, {EngineCapacityCc}cc)";
}
