using System;
using VehicleService.Domain.vo;

namespace VehicleService.Domain;

// Aggregate root: a customer's vehicle. Parts: LicensePlate, VehicleSpec, OwnerContact.
public class Vehicle
{
    public Guid Id { get; }
    public LicensePlate Plate { get; private set; }
    public VehicleSpec Spec { get; }
    public OwnerContact Owner { get; private set; }
    public int MileageKm { get; private set; }
    public DateTime? LastServicedAt { get; private set; }

    internal Vehicle(Guid id, LicensePlate plate, VehicleSpec spec, OwnerContact owner, int mileageKm)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (mileageKm < 0) throw new ArgumentOutOfRangeException(nameof(mileageKm));

        Id = id;
        Plate = plate ?? throw new ArgumentNullException(nameof(plate));
        Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        Owner = owner ?? throw new ArgumentNullException(nameof(owner));
        MileageKm = mileageKm;
    }

    public void UpdateMileage(int mileageKm)
    {
        if (mileageKm < MileageKm)
            throw new InvalidOperationException("Mileage cannot go backwards.");
        MileageKm = mileageKm;
    }

    public void ChangeOwner(OwnerContact newOwner) =>
        Owner = newOwner ?? throw new ArgumentNullException(nameof(newOwner));

    public void ChangePlate(LicensePlate newPlate) =>
        Plate = newPlate ?? throw new ArgumentNullException(nameof(newPlate));

    public void RecordService(DateTime servicedAt) => LastServicedAt = servicedAt;

    public bool IsDueForService(DateTime now) =>
        LastServicedAt is null || (now - LastServicedAt.Value).TotalDays >= 180;
}
