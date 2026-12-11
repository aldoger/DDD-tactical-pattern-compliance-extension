using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;

public interface IPlacementRequestRepository
{
    Task<PlacementRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PlacementRequest>> FindPendingByResidenceAsync(Guid residenceId, CancellationToken ct = default);
    Task<IReadOnlyList<PlacementRequest>> FindByHumanAsync(Guid humanId, CancellationToken ct = default);
    Task AddAsync(PlacementRequest request, CancellationToken ct = default);
    Task UpdateAsync(PlacementRequest request, CancellationToken ct = default);
}
