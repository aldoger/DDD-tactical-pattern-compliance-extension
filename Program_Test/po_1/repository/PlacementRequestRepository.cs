using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;

// Repository (compliant): no fields or properties of its own (C13), single pattern (C14).
public class PlacementRequestRepository : IPlacementRequestRepository
{
    public Task<PlacementRequest?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(ResidencyStorage.PlacementRequests.GetValueOrDefault(id));

    public Task<IReadOnlyList<PlacementRequest>> FindPendingByResidenceAsync(Guid residenceId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PlacementRequest>>(
            ResidencyStorage.PlacementRequests.Values
                .Where(r => r.ResidenceId == residenceId && r.IsPending())
                .OrderBy(r => r.RequestedAt)
                .ToList());

    public Task<IReadOnlyList<PlacementRequest>> FindByHumanAsync(Guid humanId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PlacementRequest>>(
            ResidencyStorage.PlacementRequests.Values.Where(r => r.HumanId == humanId).ToList());

    public Task AddAsync(PlacementRequest request, CancellationToken ct = default)
    {
        if (!ResidencyStorage.PlacementRequests.TryAdd(request.Id, request))
            throw new InvalidOperationException($"Placement request {request.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(PlacementRequest request, CancellationToken ct = default)
    {
        if (!ResidencyStorage.PlacementRequests.ContainsKey(request.Id))
            throw new KeyNotFoundException($"Placement request {request.Id} not found.");
        ResidencyStorage.PlacementRequests[request.Id] = request;
        return Task.CompletedTask;
    }
}
