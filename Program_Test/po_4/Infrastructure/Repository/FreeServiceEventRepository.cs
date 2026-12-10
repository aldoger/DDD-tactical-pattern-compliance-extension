using System;
using System.Collections.Generic;
using System.Linq;
using VehicleService.Domain;

namespace VehicleService.Infrastructure.Repository;

public class FreeServiceEventRepository
{
    private readonly Dictionary<Guid, FreeServiceEvent> _store = new();

    public FreeServiceEvent? GetById(Guid id) => _store.TryGetValue(id, out var ev) ? ev : null;

    public IReadOnlyList<FreeServiceEvent> GetActive(DateTime now) =>
        _store.Values.Where(e => e.IsActive(now)).OrderBy(e => e.EndsAt).ToList();

    public void Add(FreeServiceEvent ev)
    {
        if (_store.ContainsKey(ev.Id))
            throw new InvalidOperationException($"Free service event {ev.Id} already exists.");
        _store[ev.Id] = ev;
    }

    public void Update(FreeServiceEvent ev)
    {
        if (!_store.ContainsKey(ev.Id))
            throw new KeyNotFoundException($"Free service event {ev.Id} not found.");
        _store[ev.Id] = ev;
    }
}
