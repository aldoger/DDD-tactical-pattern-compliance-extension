using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;

public class InMemoryHumanRepository : IHumanRepository
{
    // C13 test: a repository should not have attributes of its own.
    private readonly ConcurrentDictionary<Guid, Human> _store = new();     // C13 (field)
    private DateTime _lastModifiedAt;                                      // C13 (field)

    public int Count => _store.Count;                                      // C13 (property)
    public string StorageName { get; } = "humans";                         // C13 (property)

    private void Touch() => _lastModifiedAt = DateTime.UtcNow;

    public Task<Human?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_store.GetValueOrDefault(id));

    public Task<IReadOnlyList<Human>> GetByResidenceAsync(Guid residenceId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Human>>(
            _store.Values.Where(h => h.ResidenceId == residenceId).ToList());

    public Task AddAsync(Human human, CancellationToken ct = default)
    {
        if (!_store.TryAdd(human.Id, human))
            throw new InvalidOperationException($"Human {human.Id} already exists.");
        Touch();
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Human human, CancellationToken ct = default)
    {
        if (!_store.ContainsKey(human.Id))
            throw new KeyNotFoundException($"Human {human.Id} not found.");
        _store[human.Id] = human;
        Touch();
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
