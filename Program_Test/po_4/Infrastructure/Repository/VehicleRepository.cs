using System;
using System.Collections.Generic;
using System.Linq;
using VehicleService.Domain;
using VehicleService.Domain.vo;

namespace VehicleService.Infrastructure.Repository;

public class VehicleRepository
{
    private readonly Dictionary<Guid, Vehicle> _store = new();

    public Vehicle? GetById(Guid id) => _store.TryGetValue(id, out var vehicle) ? vehicle : null;

    public Vehicle? GetByPlate(LicensePlate plate) => _store.Values.FirstOrDefault(v => v.Plate.Equals(plate));

    public IReadOnlyList<Vehicle> GetAll() => _store.Values.ToList();

    public void Add(Vehicle vehicle)
    {
        if (_store.ContainsKey(vehicle.Id))
            throw new InvalidOperationException($"Vehicle {vehicle.Id} already exists.");
        if (GetByPlate(vehicle.Plate) is not null)
            throw new InvalidOperationException($"Plate {vehicle.Plate} is already registered.");
        _store[vehicle.Id] = vehicle;
    }

    public void Update(Vehicle vehicle)
    {
        if (!_store.ContainsKey(vehicle.Id))
            throw new KeyNotFoundException($"Vehicle {vehicle.Id} not found.");
        _store[vehicle.Id] = vehicle;
    }

    public void Remove(Guid id) => _store.Remove(id);
}
