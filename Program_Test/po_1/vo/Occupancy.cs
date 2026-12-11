using System;

namespace Residency.Domain.ValueObjects;

// Value object that VIOLATES C3 (a value object does not have an identity).
// Every attribute (properties AND field) carries an "Id", so each one is reported.
// It stays immutable on purpose so that only C3 (not C4) is triggered.
public sealed class Occupancy : IEquatable<Occupancy>
{
    private readonly Guid _placementRequestId;          // C3 (field)

    public Guid HumanId { get; }                        // C3 (property)
    public Guid ResidenceId { get; }                    // C3 (property)
    public Guid? HeadOfHouseholdId { get; }             // C3 (property)

    private Occupancy(Guid humanId, Guid residenceId, Guid? headOfHouseholdId, Guid placementRequestId)
    {
        if (humanId == Guid.Empty) throw new ArgumentException("Human is required.", nameof(humanId));
        if (residenceId == Guid.Empty) throw new ArgumentException("Residence is required.", nameof(residenceId));

        HumanId = humanId;
        ResidenceId = residenceId;
        HeadOfHouseholdId = headOfHouseholdId;
        _placementRequestId = placementRequestId;
    }

    public static Occupancy Of(Guid humanId, Guid residenceId, Guid? headOfHouseholdId, Guid placementRequestId) =>
        new(humanId, residenceId, headOfHouseholdId, placementRequestId);

    public Occupancy WithHead(Guid headOfHouseholdId) =>
        new(HumanId, ResidenceId, headOfHouseholdId, _placementRequestId);

    public bool IsHeadOfHousehold() => HeadOfHouseholdId == HumanId;

    public bool CameFrom(Guid placementRequestId) => _placementRequestId == placementRequestId;

    public bool Equals(Occupancy? other) =>
        other is not null &&
        HumanId == other.HumanId &&
        ResidenceId == other.ResidenceId &&
        HeadOfHouseholdId == other.HeadOfHouseholdId &&
        _placementRequestId == other._placementRequestId;

    public override bool Equals(object? obj) => Equals(obj as Occupancy);

    public override int GetHashCode() =>
        HashCode.Combine(HumanId, ResidenceId, HeadOfHouseholdId, _placementRequestId);
}
