using System;
using VehicleService.Domain;
using VehicleService.Domain.vo;

namespace VehicleService.Factory;

// Factory for the Vehicle aggregate root and its value-object parts.
public static class VehicleFactory
{
    public static Vehicle Create(string plate, string brand, string model, int productionYear, int engineCapacityCc,
        string ownerNationalIdNumber, string ownerName, string ownerPhoneNumber, int mileageKm)
    {
        return new Vehicle(
            Guid.NewGuid(),
            LicensePlate.Parse(plate),
            new VehicleSpec(brand, model, productionYear, engineCapacityCc),
            new OwnerContact(ownerNationalIdNumber, ownerName, ownerPhoneNumber),
            mileageKm);
    }
}
