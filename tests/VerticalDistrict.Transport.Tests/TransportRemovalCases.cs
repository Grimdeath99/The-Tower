using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

internal static class TransportRemovalCases
{
    public static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        cases.Add(("Removal: preserve the last permitted transfer for queued and riding passengers", RequiredLink));
        cases.Add(("Removal: keep transfer walkers connected and allow a detour back via the escalator", RequiredBank));
        cases.Add(("Removal: a disconnected wing is not an alternative until both walkways exist", SplitTransfer));
        cases.Add(("Removal: a busy bank drains safely and its queue reroutes before demolition", DrainBank));
        cases.Add(("Removal: even an empty car must land after its hall call is cancelled", EmptyCar));
        cases.Add(("Removal: let assigned passengers clear the hall before removing both shafts", AssignedApproach));

        ConstructionWorld World()
        {
            var world = new ConstructionWorld(catalog, 250_000_000, 7);
            Good(world.BuildFloor(1)); Good(world.BuildFloor(2));
            return world;
        }

        void DrainBank()
        {
            var world = World();
            var t = new TransportSystem(world);
            Good(t.InstallBank(new(1, 2, 0, 2, [0, 2], Capacity: 1, TravelTicksPerFloor: 5)));
            Good(t.RequestJourney(17, 0, 2, 2, 2));
            Good(t.RequestJourney(18, 0, 2, 2, 2));
            BlockedBank(t);
            Until(t, () => t.Cars.Single().State == CarState.Traveling);
            Check(t.JourneyFor(17)!.State == JourneyState.Riding && t.JourneyFor(18)!.State == JourneyState.Waiting);
            BlockedBank(t);
            Good(t.BuildStair(0, 6));
            Good(t.BuildStair(1, 6));
            Good(t.SetBankOutOfService(1, true));
            BlockedBank(t);
            Until(t, () => t.Cars.Single().State == CarState.OutOfService);
            Check(t.JourneyFor(17)!.Floor == 2 && t.Banks.Single().WaitingCount == 0);
            Good(t.ValidateRemoveBank(1));
            Good(t.RemoveBank(1));
            Check(t.Banks.Count == 0 && t.Cars.Count == 0 && t.Stairs.Count == 2);
            var resumed = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            Until(t, () => t.Journeys.All(j => j.State == JourneyState.Arrived));
            Until(resumed, () => resumed.Journeys.All(j => j.State == JourneyState.Arrived));
            Check(t.Journeys.Count == 2 && Snapshot(t) == Snapshot(resumed));
        }

        void EmptyCar()
        {
            var t = new TransportSystem(World());
            Good(t.InstallBank(new(1, 2, 0, 2, [0, 2], TravelTicksPerFloor: 5)));
            Good(t.RequestJourney(17, 2, 2, 0, 2));
            Until(t, () => t.Cars.Single().State == CarState.Traveling);
            Good(t.CancelJourney(17));
            Check(t.Cars.Single().PassengerCount == 0 && t.Banks.Single().WaitingCount == 0);
            BlockedBank(t);
            Good(t.SetBankOutOfService(1, true));
            BlockedBank(t);
            Until(t, () => t.Cars.Single().State == CarState.OutOfService);
            Good(t.RemoveBank(1));
            Check(!t.Occupies(2, 1));
        }

        void AssignedApproach()
        {
            var t = new TransportSystem(World());
            Good(t.InstallBank(new(1, 1, 0, 2, [0, 2], Capacity: 1)));
            Good(t.AddCar(1, 2, 5));
            Good(t.RequestJourney(17, 0, 1, 2, 1));
            Good(t.RequestJourney(18, 0, 1, 2, 1));
            t.Step(1);
            Good(t.CancelJourney(17));
            Check(t.JourneyFor(18) is { State: JourneyState.Walking, CarId: 2 } &&
                  t.Banks.Single().WaitingCount == 0 && t.Cars.All(c => c.PassengerCount == 0));
            BlockedBank(t);
            Good(t.SetBankOutOfService(1, true));
            BlockedBank(t);
            Until(t, () => t.ValidateRemoveBank(1).Success);
            Good(t.RemoveBank(1));
            Check(!t.Occupies(1, 0) && !t.Occupies(5, 0) && t.Cars.Count == 0);
        }

        static void BlockedBank(TransportSystem t)
        {
            var before = Snapshot(t);
            var preview = t.ValidateRemoveBank(1);
            Check(!preview.Success && preview == t.RemoveBank(1) && Snapshot(t) == before);
            Check(preview.Message.Contains(t.Banks.Single().IsOutOfService ? "Resume the clock" : "Pause service"));
        }

        void RequiredLink()
        {
            var world = World();
            var t = new TransportSystem(world);
            Good(t.InstallBank(new(1, 2, 0, 1, [0, 1])));
            Good(t.BuildEscalator(1, 6, 1));
            Good(t.InstallBank(new(2, 18, 1, 2, [1, 2], ServiceOnly: true)));
            Good(t.RequestJourney(17, 0, 2, 2, 6));
            Check(t.JourneyFor(17)!.State == JourneyState.Waiting);
            Rejected(t, () => t.ValidateRemoveStair(1, 6), () => t.RemoveStair(1, 6));
            Until(t, () => t.JourneyFor(17)!.State == JourneyState.Riding && t.Cars[0].State == CarState.Traveling);
            Rejected(t, () => t.ValidateRemoveStair(1, 6), () => t.RemoveStair(1, 6));
            Good(t.BuildEscalator(1, 24, -1));
            var active = JsonSerializer.Serialize(t.JourneyFor(17));
            Good(t.ValidateRemoveStair(1, 6)); Good(t.RemoveStair(1, 6));
            Check(active == JsonSerializer.Serialize(t.JourneyFor(17)));
            // Still in the first car, with the old escalator in the itinerary until alighting.
            Rejected(t, () => t.ValidateRemoveStair(1, 24), () => t.RemoveStair(1, 24));
            var resumed = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            Rejected(resumed, () => resumed.ValidateRemoveStair(1, 24), () => resumed.RemoveStair(1, 24));
            Until(t, () => t.JourneyFor(17)!.State == JourneyState.Arrived);
            Until(resumed, () => resumed.JourneyFor(17)!.State == JourneyState.Arrived);
            Check(Snapshot(t) == Snapshot(resumed));
            Good(t.RemoveStair(1, 24));
        }

        void RequiredBank()
        {
            var t = new TransportSystem(World());
            Good(t.BuildEscalator(0, 2, 1));
            Good(t.InstallBank(new(1, 8, 1, 2, [1, 2])));
            Good(t.RequestJourney(17, 0, 2, 2, 8));
            t.Step(1);
            Check(t.JourneyFor(17)!.DrawFloor is > 0 and < 1);
            // A passenger aboard the escalator still needs a route from its exit.
            Rejected(t, () => t.ValidateRemoveBank(1), () => t.RemoveBank(1));
            Until(t, () => t.JourneyFor(17) is { State: JourneyState.Walking, Floor: 1, X: > 2 and < 8 });
            Rejected(t, () => t.ValidateRemoveBank(1), () => t.RemoveBank(1));
            // The new bank starts on G. The same escalator now provides a return path to it.
            Good(t.InstallBank(new(2, 24, 0, 2, [0, 2])));
            Good(t.RemoveBank(1));
            Until(t, () => t.JourneyFor(17)!.State == JourneyState.Arrived);
        }

        void SplitTransfer()
        {
            var world = new ConstructionWorld(catalog, 250_000_000, 7);
            for (var level = 1; level <= 2; level++)
            {
                Good(world.BuildFloorSpan(level, 0, 10));
                Good(world.BuildFloorSpan(level, 18, 28));
            }
            var t = new TransportSystem(world);
            Good(t.BuildStair(0, 2));
            Good(t.InstallBank(new(1, 7, 1, 2, [1, 2])));
            Good(t.InstallBank(new(2, 20, 1, 2, [1, 2])));
            Good(t.RequestJourney(17, 0, 2, 2, 7));
            t.Step(1);
            Rejected(t, () => t.ValidateRemoveBank(1), () => t.RemoveBank(1));
            Good(world.BuildFloorSpan(1, 10, 18));
            Rejected(t, () => t.ValidateRemoveBank(1), () => t.RemoveBank(1));
            Good(world.BuildFloorSpan(2, 10, 18));
            Good(t.ValidateRemoveBank(1)); Good(t.RemoveBank(1));
            Until(t, () => t.JourneyFor(17)!.State == JourneyState.Arrived);
        }
    }

    private static void Rejected(TransportSystem t, Func<CommandResult> check, Func<CommandResult> commit)
    {
        var saved = Snapshot(t);
        var preview = check();
        Check(!preview.Success && preview.Message.Contains("#17") && preview == check() && preview == commit());
        Check(Snapshot(t) == saved);
    }
    private static string Snapshot(TransportSystem t) => JsonSerializer.Serialize(t.CaptureSnapshot());
    private static void Until(TransportSystem t, Func<bool> test)
    {
        for (var i = 0; i < 250 && !test(); i++) t.Step(t.CurrentTick + 1);
        Check(test());
    }
    private static void Good(CommandResult result) { if (!result.Success) throw new Exception(result.Message); }
    private static void Check(bool success) { if (!success) throw new Exception("Transfer safety assertion failed."); }
}
