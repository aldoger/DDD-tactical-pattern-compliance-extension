using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Residency.Domain.Entities;
using Residency.Domain.ValueObjects;

namespace Residency.Domain.Repositories;

public interface IResidenceRepository
{
    Task<Residence?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Residence?> GetByAddressAsync(Address address, CancellationToken ct = default);
    Task<IReadOnlyList<Residence>> ListAsync(CancellationToken ct = default);
    Task AddAsync(Residence residence, CancellationToken ct = default);
    Task UpdateAsync(Residence residence, CancellationToken ct = default);
    Task RemoveAsync(Guid id, CancellationToken ct = default);
}
