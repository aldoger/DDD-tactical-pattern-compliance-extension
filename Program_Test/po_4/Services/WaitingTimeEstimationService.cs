using System;
using VehicleService.Domain;

namespace VehicleService.Services;

// Domain service: estimates how long a vehicle still has to wait. Stateless.
public class WaitingTimeEstimationService
{
    public TimeSpan Estimate(ServiceQueue queue, Guid vehicleId, int availableMechanics, TimeSpan averageServiceDuration)
    {
        if (queue is null) throw new ArgumentNullException(nameof(queue));
        if (availableMechanics <= 0) throw new ArgumentOutOfRangeException(nameof(availableMechanics));
        if (averageServiceDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(averageServiceDuration));

        var position = queue.PositionOf(vehicleId);
        if (position == 0) return TimeSpan.Zero;

        // Vehicles ahead are served in parallel rounds, one per available mechanic.
        var roundsAhead = (position - 1) / availableMechanics;
        return TimeSpan.FromTicks(averageServiceDuration.Ticks * roundsAhead);
    }

    public TimeSpan EstimateQueueLength(ServiceQueue queue, int availableMechanics, TimeSpan averageServiceDuration)
    {
        if (queue is null) throw new ArgumentNullException(nameof(queue));
        if (availableMechanics <= 0) throw new ArgumentOutOfRangeException(nameof(availableMechanics));

        var rounds = (int)Math.Ceiling(queue.CountWaiting() / (double)availableMechanics);
        return TimeSpan.FromTicks(averageServiceDuration.Ticks * rounds);
    }
}
