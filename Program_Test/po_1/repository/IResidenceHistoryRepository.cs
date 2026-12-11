using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;

public interface IResidenceHistoryRepository
{
    Task<ResidenceHistoryEntry?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ResidenceHistoryEntry?> FindCurrentByHumanAsync(Guid humanId, CancellationToken ct = default);
    Task<IReadOnlyList<ResidenceHistoryEntry>> FindByResidenceAsync(Guid residenceId, CancellationToken ct = default);
    Task AddAsync(ResidenceHistoryEntry entry, CancellationToken ct = default);
    Task UpdateAsync(ResidenceHistoryEntry entry, CancellationToken ct = default);
}
