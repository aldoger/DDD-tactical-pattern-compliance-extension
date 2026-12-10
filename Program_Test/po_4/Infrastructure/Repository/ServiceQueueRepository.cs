using System;
using System.Collections.Generic;
using System.Linq;
using VehicleService.Domain;

namespace VehicleService.Infrastructure.Repository;

// One ServiceQueue per day.
public class ServiceQueueRepository
{
    private readonly Dictionary<DateOnly, ServiceQueue> _store = new();

    public ServiceQueue? GetByDate(DateOnly serviceDate) =>
        _store.TryGetValue(serviceDate, out var queue) ? queue : null;

    public IReadOnlyList<ServiceQueue> GetAll() => _store.Values.ToList();

    public void Save(ServiceQueue queue)
    {
        if (queue is null) throw new ArgumentNullException(nameof(queue));
        _store[queue.ServiceDate] = queue;
    }

    public void Remove(DateOnly serviceDate) => _store.Remove(serviceDate);
}
