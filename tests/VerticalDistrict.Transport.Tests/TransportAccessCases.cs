using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

internal static class TransportAccessCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        cases.Add(("Activity access: every matrix cell agrees between planning and actual traversal", Matrix));
        cases.Add(("Activity access: freight admits staff and excludes the public after resizing and reloading", Freight));
        cases.Add(("Activity access: one person's commute and duty use different routes without replacing active travel", ActivityChanges));
        cases.Add(("Activity access: permission edits prevent both approaching and queued passengers from boarding", ElevatorEntry));
        cases.Add(("Activity access: replacing an approached stair with an escalator cannot admit a duty worker", ConnectionEntry));
        cases.Add(("Activity access: a transfer cannot combine public and duty-only elevator permissions", Transfers));
        cases.Add(("Activity access: configured walking and connection timing survives exact continuation", Timings));
        cases.Add(("Activity access: profile copies, query cache and invalid activity commands preserve state", ProfilePurity));
        cases.Add(("Activity access: explicit duty travel retains activity across multi-car save checkpoints", SavedActivity));

        ConstructionWorld World(int top = 3)
        {
            var world = new ConstructionWorld(catalog, 2_000_000_000, 5);
            for (var floor = 1; floor <= top; floor++) Must(world.BuildFloor(floor));
            return world;
        }

        void Freight()
        {
            var world = World();
            var system = new TransportSystem(world);
            Must(system.InstallBank(new(1, 2, 0, 2, [0, 1, 2], system.Ruleset.SeatsFor("freight"),
                ServiceOnly: true, TypeId: "freight")));
            Must(system.ResizeBank(1, 0, 3, 5));
            Check(system.Banks.Single().Definition is { TypeId: "freight", Capacity: 10, ServiceOnly: true });
            foreach (var activity in Enum.GetValues<TransportActivity>())
            {
                Check(system.CanReach(0, 2, 2, 2, activity) == (activity != TransportActivity.Public),
                    $"Unexpected freight access for {activity}.");
                Must(system.RequestJourney(1 + (int)activity, 0, 2, 2, 2, activity));
            }
            Until(system, () => system.Cars.Single().State == CarState.Traveling);
            Check(system.Cars.Single().PassengerCount == 5 && system.JourneyFor(1)!.State == JourneyState.Unreachable);
            var restored = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot());
            Check(Snapshot(restored) == Snapshot(system));
            Step(restored, 20);
            Check(restored.Journeys.All(j => j.State == (j.Activity == TransportActivity.Public
                ? JourneyState.Unreachable : JourneyState.Arrived)));
        }

        void Matrix()
        {
            foreach (var activity in Enum.GetValues<TransportActivity>())
            foreach (var family in Enum.GetValues<TransportFamily>())
            foreach (var express in family is TransportFamily.PublicElevator or TransportFamily.ServiceElevator ? new[] { false, true } : new[] { false })
            {
                var system = new TransportSystem(World());
                var elevator = family is TransportFamily.PublicElevator or TransportFamily.ServiceElevator;
                var top = elevator ? 2 : 1;
                if (family == TransportFamily.Stair) Must(system.BuildStair(0, 2));
                else if (family == TransportFamily.Escalator) Must(system.BuildEscalator(0, 2, 1));
                else Must(system.InstallBank(new(1, 2, 0, 2, express ? [0, 2] : [0, 1, 2], ServiceOnly: family == TransportFamily.ServiceElevator)));
                var duty = activity is TransportActivity.HousekeepingDuty or TransportActivity.WasteDuty or TransportActivity.MaintenanceDuty;
                var expected = family == TransportFamily.Stair || (family == TransportFamily.ServiceElevator ? duty : !duty);
                Check(system.CanReach(0, 2, top, 2, activity) == expected, $"Wrong planning cell {activity}/{family}.");
                Check(system.DiagnoseRoute(0, 2, top, 2, activity).Status == (expected ? RouteStatus.Reachable : RouteStatus.AccessDenied));
                Must(system.RequestJourney(1, 0, 2, top, 2, activity));
                Check(system.JourneyFor(1)!.Activity == activity && system.JourneyFor(1)!.Service == duty);
                if (expected)
                {
                    var traversed = false;
                    for (var second = 0; second < 100 && system.JourneyFor(1)!.State != JourneyState.Arrived; second++)
                    {
                        Step(system);
                        traversed |= elevator ? system.JourneyFor(1)!.State == JourneyState.Riding
                            : system.JourneyFor(1)!.State == JourneyState.Walking && system.JourneyFor(1)!.DrawFloor is > 0 and < 1;
                    }
                    Check(traversed && system.JourneyFor(1) is { State: JourneyState.Arrived, X: 2 }, $"No actual traversal for {activity}/{family}.");
                    if (family == TransportFamily.Stair)
                    {
                        Must(system.RequestJourney(1, 1, 2, 0, 2, activity)); Until(system, () => system.JourneyFor(1)!.State == JourneyState.Arrived);
                        Check(system.JourneyFor(1)!.Floor == 0);
                    }
                }
                else
                {
                    Step(system, 30);
                    Check(system.JourneyFor(1) is { State: JourneyState.Unreachable, Floor: 0, X: 2 }
                        && system.Cars.All(car => car.PassengerCount == 0) && system.Metrics.WaitSampleCount == 0);
                }
            }
        }

        void ActivityChanges()
        {
            var system = new TransportSystem(World());
            Must(system.InstallBank(new(1, 2, 0, 2, [0, 2])));
            Must(system.InstallBank(new(2, 5, 0, 2, [0, 2], ServiceOnly: true)));
            Must(system.RequestJourney(7, 0, 2, 2, 2, TransportActivity.StaffCommute));
            Until(system, () => system.JourneyFor(7)!.State == JourneyState.Riding);
            var before = Snapshot(system);
            Check(!system.RequestJourney(7, 0, 5, 2, 5, TransportActivity.HousekeepingDuty).Success && before == Snapshot(system));
            Check(system.JourneyFor(7) is { BankId: 1, Activity: TransportActivity.StaffCommute, Service: false });
            Until(system, () => system.JourneyFor(7)!.State == JourneyState.Arrived);
            Must(system.RequestJourney(7, 2, 2, 0, 2, TransportActivity.HousekeepingDuty));
            Until(system, () => system.JourneyFor(7)!.State == JourneyState.Riding);
            Check(system.JourneyFor(7) is { BankId: 2, Activity: TransportActivity.HousekeepingDuty, Service: true });
            Until(system, () => system.JourneyFor(7)!.State == JourneyState.Arrived);
            Check(!system.CanReach(0, 2, 2, 2, service: true) || system.DiagnoseRoute(0, 2, 2, 2, true).Route.All(l => l.BankId != 1));
            Must(system.RequestJourney(7, 0, 5, 2, 5, service: true));
            Check(system.JourneyFor(7)!.Activity == TransportActivity.MaintenanceDuty);
        }

        void ElevatorEntry()
        {
            foreach (var activity in new[] { TransportActivity.Public, TransportActivity.HousekeepingDuty })
            foreach (var approach in new[] { false, true })
            {
                var system = new TransportSystem(World()); var service = TransportRuleset.IsDuty(activity);
                Must(system.InstallBank(new(1, 5, 0, 2, [0, 2], ServiceOnly: service)));
                Must(system.RequestJourney(1, 0, approach ? 0 : 5, 2, 5, activity)); Step(system);
                Must(system.ConfigureBank(system.Banks[0].Definition with { ServiceOnly = !service, TypeId = !service ? "service" : "local" }));
                Until(system, () => system.JourneyFor(1)!.State == JourneyState.Unreachable);
                Check(system.JourneyFor(1) is { Floor: 0, X: 5 } && system.Metrics.WaitSampleCount == 0
                    && system.Cars.All(car => car.PassengerCount == 0), "Denied passenger entered after policy edit.");
                Must(system.ConfigureBank(system.Banks[0].Definition with { ServiceOnly = service, TypeId = service ? "service" : "local" }));
                Until(system, () => system.JourneyFor(1)!.State == JourneyState.Arrived);
            }
        }

        void ConnectionEntry()
        {
            var system = new TransportSystem(World()); Must(system.BuildStair(0, 5));
            Must(system.RequestJourney(1, 0, 0, 1, 5, TransportActivity.WasteDuty)); Step(system, 2);
            Must(system.RemoveStair(0, 5)); Must(system.BuildEscalator(0, 5, 1));
            Until(system, () => system.JourneyFor(1)!.State == JourneyState.Unreachable);
            Check(system.JourneyFor(1) is { Floor: 0, X: 5 });
            Must(system.RemoveStair(0, 5)); Must(system.BuildStair(0, 5)); Step(system, 3);
            Check(system.JourneyFor(1)!.DrawFloor is > 0 and < 1);
            var before = Snapshot(system);
            Check(!system.CancelJourney(1).Success && !system.RemoveStair(0, 5).Success && before == Snapshot(system));
            Until(system, () => system.JourneyFor(1)!.State == JourneyState.Arrived);
        }

        void Transfers()
        {
            var system = new TransportSystem(World());
            Must(system.InstallBank(new(1, 2, 0, 1, [0, 1])));
            Must(system.InstallBank(new(2, 6, 1, 2, [1, 2], ServiceOnly: true)));
            foreach (var activity in Enum.GetValues<TransportActivity>())
                Check(system.DiagnoseRoute(0, 2, 2, 6, activity).Status == RouteStatus.AccessDenied);
            Must(system.BuildStair(0, 9));
            var route = system.DiagnoseRoute(0, 2, 2, 6, TransportActivity.HousekeepingDuty);
            Check(route.Status == RouteStatus.Reachable && route.Route.Any(l => l.Kind == RouteKind.Stair)
                && route.Route.Where(l => l.Kind == RouteKind.Elevator).All(l => l.BankId == 2));
            Must(system.RequestJourney(1, 0, 2, 2, 6, TransportActivity.HousekeepingDuty));
            Until(system, () => system.JourneyFor(1)!.State == JourneyState.Riding);
            Check(system.JourneyFor(1)!.BankId == 2);
            Until(system, () => system.JourneyFor(1)!.State == JourneyState.Arrived);
            Check(system.DiagnoseRoute(0, 2, 2, 6, TransportActivity.Public).Status == RouteStatus.AccessDenied);
            Must(system.SetBankOutOfService(2, true));
            Check(system.DiagnoseRoute(0, 2, 2, 6, TransportActivity.HousekeepingDuty).Status == RouteStatus.TemporarilyUnavailable);
        }

        void Timings()
        {
            foreach (var escalator in new[] { false, true })
            {
                var rules = new TransportRuleset { WalkTicksPerBay = 3, StairTravelTicks = 41, EscalatorTravelTicks = 13 };
                var world = World(); var system = new TransportSystem(world, rules);
                if (escalator) Must(system.BuildEscalator(0, 3, 1)); else Must(system.BuildStair(0, 3));
                Must(system.RequestJourney(1, 0, 1, 1, 5, TransportActivity.Public)); Step(system, 7);
                Check(system.JourneyFor(1)!.DrawFloor is > 0 and < 1);
                var restored = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot(), rules);
                var duration = 12 + (escalator ? 13 : 41);
                while (system.CurrentTick < duration)
                {
                    Check(system.JourneyFor(1)!.State != JourneyState.Arrived); Step(system); Step(restored);
                    Check(Snapshot(system) == Snapshot(restored));
                }
                Check(system.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 1, X: 5 });
            }
            var walking = new TransportSystem(World(), new TransportRuleset { WalkTicksPerBay = 3 });
            Must(walking.RequestJourney(1, 0, 1, 0, 5)); Step(walking, 6); Must(walking.CancelJourney(1));
            Check(walking.JourneyFor(1)!.X == 3, "Cancellation ignored configured walking speed.");
            var slowWait = new TransportSystem(World(), new TransportRuleset { ExpectedElevatorWaitTicks = 1000 });
            Must(slowWait.InstallBank(new(1, 1, 0, 2, [0, 2]))); Must(slowWait.BuildStair(0, 5)); Must(slowWait.BuildStair(1, 5));
            Check(slowWait.DiagnoseRoute(0, 1, 2, 1).Route.Count(l => l.Kind == RouteKind.Stair) == 2);
        }

        void ProfilePurity()
        {
            var rules = new TransportRuleset(); var system = new TransportSystem(World(), rules);
            Must(system.InstallBank(new(1, 2, 0, 2, [0, 2])));
            rules.Access.Single(a => a.Family == TransportFamily.PublicElevator).Activities[0] = TransportActivity.WasteDuty;
            var exposed = system.Ruleset; exposed.Access.Single(a => a.Family == TransportFamily.PublicElevator).Activities[0] = TransportActivity.WasteDuty;
            var before = Snapshot(system);
            for (var i = 0; i < 10; i++)
            {
                Check(system.CanReach(0, 2, 2, 2, TransportActivity.Public));
                Check(!system.CanReach(0, 2, 2, 2, TransportActivity.WasteDuty));
                Check(system.DiagnoseRoute(0, 2, 2, 2, TransportActivity.WasteDuty).Status == RouteStatus.AccessDenied);
            }
            Check(!system.RequestJourney(1, 0, 2, 2, 2, (TransportActivity)999).Success
                && !system.CanReach(0, 2, 2, 2, (TransportActivity)999) && before == Snapshot(system));
            var custom = new TransportRuleset { Access = new TransportRuleset().Access.Select(rule => rule.Family == TransportFamily.PublicElevator
                ? rule with { Activities = [TransportActivity.Public, TransportActivity.SecurityDuty] } : rule).ToArray() };
            var restricted = new TransportSystem(World(), custom); Must(restricted.InstallBank(new(1, 2, 0, 2, [0, 2])));
            Check(!restricted.CanReach(0, 2, 2, 2, TransportActivity.StaffCommute)
                && restricted.CanReach(0, 2, 2, 2, TransportActivity.SecurityDuty));
        }

        void SavedActivity()
        {
            var world = World(); var system = new TransportSystem(world);
            Must(system.InstallBank(new(1, 2, 0, 3, [0, 3], 2, ServiceOnly: true))); Must(system.AddCar(1, 2, 5));
            for (var id = 1; id <= 9; id++) Must(system.RequestJourney(id, 0, 2, 3, 2,
                id % 3 == 0 ? TransportActivity.WasteDuty : id % 3 == 1 ? TransportActivity.HousekeepingDuty : TransportActivity.MaintenanceDuty));
            Step(system, 2); var restored = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot());
            for (var second = 0; second < 200; second++)
            {
                Step(system); Step(restored); Check(Snapshot(system) == Snapshot(restored));
                if (second is 10 or 30) restored = TransportSystem.RestoreSnapshot(world, restored.CaptureSnapshot());
            }
            Check(system.Journeys.All(j => j.State == JourneyState.Arrived && j.Service && !j.LegacyTraversalAdmission));
        }
    }

    private static string Snapshot(TransportSystem system) => JsonSerializer.Serialize(system.CaptureSnapshot());
    private static void Step(TransportSystem system, int seconds = 1)
    {
        for (var i = 0; i < seconds; i++) system.Step(system.CurrentTick + 1);
    }
    private static void Until(TransportSystem system, Func<bool> done)
    {
        for (var i = 0; i < 2000 && !done(); i++) Step(system);
        Check(done(), "Journey did not reach its expected state.");
    }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool condition, string message = "Transport access assertion failed.")
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
