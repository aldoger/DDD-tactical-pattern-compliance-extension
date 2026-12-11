using System;
using System.Collections.Concurrent;
using Residency.Domain.Entities;

namespace Residency.Domain.Repositories;

// Shared in-memory backing store, so repositories themselves don't need attributes (C13).
public static class ResidencyStorage
{
    public static ConcurrentDictionary<Guid, PlacementRequest> PlacementRequests { get; } = new();
    public static ConcurrentDictionary<Guid, ResidenceHistoryEntry> ResidenceHistory { get; } = new();
}
