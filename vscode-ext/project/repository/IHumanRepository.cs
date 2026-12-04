using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;

public interface IHumanRepository
{
    Task<Human?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Human>> GetByResidenceAsync(Guid residenceId, CancellationToken ct = default);
    Task AddAsync(Human human, CancellationToken ct = default);
    Task UpdateAsync(Human human, CancellationToken ct = default);
    Task RemoveAsync(Guid id, CancellationToken ct = default);
}
