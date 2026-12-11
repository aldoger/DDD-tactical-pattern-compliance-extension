using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;
using Residency.Domain.ValueObjects;

namespace Residency.Domain.Repositories;

public class InMemoryResidenceRepository : IResidenceRepository
{
    // C13 test: a repository should not have attributes of its own.
    private readonly ConcurrentDictionary<Guid, Residence> _store = new(); // C13 (field)
    private int _version;                                                  // C13 (field)

    public int Count => _store.Count;                                      // C13 (property)
    public int Version => _version;                                        // C13 (property)

    public Task<Residence?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_store.GetValueOrDefault(id));

    public Task<Residence?> GetByAddressAsync(Address address, CancellationToken ct = default) =>
        Task.FromResult(_store.Values.FirstOrDefault(r => r.Address == address));

    public Task<IReadOnlyList<Residence>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Residence>>(_store.Values.ToList());

    public Task AddAsync(Residence residence, CancellationToken ct = default)
    {
        if (!_store.TryAdd(residence.Id, residence))
            throw new InvalidOperationException($"Residence {residence.Id} already exists.");
        _version++;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Residence residence, CancellationToken ct = default)
    {
        if (!_store.ContainsKey(residence.Id))
            throw new KeyNotFoundException($"Residence {residence.Id} not found.");
        _store[residence.Id] = residence;
        _version++;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
