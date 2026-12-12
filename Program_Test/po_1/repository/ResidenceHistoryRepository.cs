using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;


public partial class ResidenceHistoryRepository : IResidenceHistoryRepository
{
    public Task<ResidenceHistoryEntry?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(ResidencyStorage.ResidenceHistory.GetValueOrDefault(id));

    public Task<ResidenceHistoryEntry?> FindCurrentByHumanAsync(Guid humanId, CancellationToken ct = default) =>
        Task.FromResult(ResidencyStorage.ResidenceHistory.Values
            .FirstOrDefault(e => e.HumanId == humanId && e.IsCurrent()));

    public Task<IReadOnlyList<ResidenceHistoryEntry>> FindByResidenceAsync(Guid residenceId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ResidenceHistoryEntry>>(
            ResidencyStorage.ResidenceHistory.Values
                .Where(e => e.ResidenceId == residenceId)
                .OrderBy(e => e.MovedInAt)
                .ToList());

    public Task AddAsync(ResidenceHistoryEntry entry, CancellationToken ct = default)
    {
        if (!ResidencyStorage.ResidenceHistory.TryAdd(entry.Id, entry))
            throw new InvalidOperationException($"History entry {entry.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(ResidenceHistoryEntry entry, CancellationToken ct = default)
    {
        if (!ResidencyStorage.ResidenceHistory.ContainsKey(entry.Id))
            throw new KeyNotFoundException($"History entry {entry.Id} not found.");
        ResidencyStorage.ResidenceHistory[entry.Id] = entry;
        return Task.CompletedTask;
    }
}
