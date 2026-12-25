namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    /// <summary>
    /// Prepare a replacement for the existing journey inside a single construction command.
    /// No queues, riders, counters or simulation clocks change until the command commits.
    /// A stair user or rider completes the occupied leg before using the new onward route.
    /// </summary>
    internal Action? PrepareDiversion(long personId, int destinationFloor, int destinationX, bool stepFree = false)
    {
        if (!_journeys.TryGetValue(personId, out var current)) return null;
        var floor = current.Floor;
        var x = current.X;
        var retained = current.State is JourneyState.Riding or JourneyState.Walking ? current.CurrentLeg : null;
        var remaining = current.RemainingTicks;
        var duration = current.LegDuration;
        if (retained is { Kind: RouteKind.Walk } walk && !DeckFor(walk).HasValue)
        {
            // A horizontal walker can turn at any bay. Keep the final fraction of the
            // current step on profiles where one bay takes multiple simulation ticks.
            int distance = Math.Abs(walk.ToX - walk.FromX);
            if (duration % distance == 0)
            {
                int direction = Math.Sign(walk.ToX - walk.FromX);
                int elapsed = duration - remaining;
                duration /= distance;
                x = walk.FromX + direction * (elapsed / duration);
                int fraction = elapsed % duration;
                remaining = fraction == 0 ? 0 : duration - fraction;
                retained = remaining == 0 ? null : walk with { FromX = x, ToX = x + direction };
            }
        }
        if (retained is { Kind: RouteKind.Elevator } ride
            && _banks.TryGetValue(ride.BankId, out var bank) && bank.Cars.TryGetValue(ride.CarId, out var car)
            && IsUnavailable(bank, car) && car.State == CarState.Traveling)
        {
            // A disabled car is already committed to unloading everyone at its next safe stop.
            retained = ride with { ToFloor = car.TargetFloor };
        }
        var fromFloor = retained?.ToFloor ?? floor;
        var fromX = retained?.ToX ?? x;
        stepFree |= current.StepFree;
        if (stepFree && retained is { Kind: RouteKind.Stair }) return null;
        var onward = FindRoute(fromFloor, fromX, destinationFloor, destinationX, current.Activity, stepFree: stepFree);
        if (onward == null || onward.Length + (retained == null ? 0 : 1) > 10000) return null;
        long waited = current.TotalWaitTicks;
        if (current.State == JourneyState.Waiting || current.RejoiningQueue || current.State == JourneyState.Walking && current.AssignedCarId != null)
            waited += CurrentTick - current.WaitSinceTick;
        if (waited > int.MaxValue) return null;
        var next = new Journey(personId, floor, x, destinationFloor, destinationX, current.Activity, 1200)
        {
            StepFree = stepFree,
            Route = retained == null ? [.. onward] : [retained, .. onward],
            RouteVersion = current.LegacyTraversalAdmission ? -1 : _topologyVersion,
            CompletedRides = current.CompletedRides,
            TotalWaitTicks = (int)waited
        };
        if (retained == null) BeginLeg(next);
        else
        {
            next.State = current.State;
            next.LegacyTraversalAdmission = current.LegacyTraversalAdmission;
            next.RemainingTicks = remaining;
            next.LegDuration = duration;
            // Car membership belongs to the passenger ID. A hall call or an approach
            // assignment can be released immediately, but the car retains its rider.
            if (current.State == JourneyState.Riding) next.AssignedCarId = current.AssignedCarId;
        }
        return () =>
        {
            // Diverting a live trip ends its original request unserved. TotalWaitTicks
            // includes earlier requests by this rider, so each new trip has a baseline.
            JourneyFinished?.Invoke(personId, current.TotalWaitTicks, current.CompletedRides, false);
            _journeys[personId] = next;
            JourneyStarted?.Invoke(personId, (int)waited, current.CompletedRides);
            ObserveOutcome(next);
        };
    }
}
