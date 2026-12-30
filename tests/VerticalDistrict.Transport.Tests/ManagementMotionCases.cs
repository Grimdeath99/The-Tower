using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class ManagementMotionCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        const int x = 4;
        (ConstructionWorld, TransportSystem) Tower(BankDefinition bank)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int i = 1; i <= bank.MaxFloor + 1; i++) Pass(world.BuildFloor(i));
            var system = new TransportSystem(world);
            Pass(system.InstallBank(bank));
            return (world, system);
        }

        cases.Add(("Per-car service: shared bank allows transfers but never joins disjoint routes", () =>
        {
            var (world, system) = Tower(HighCapacityLift.Large.Definition(1, x, 0, 6, 2, []));
            Pass(system.ConfigureCar(1, 1, [0, 2, 6], 2));
            Pass(system.ConfigureCar(1, 2, [0, 4, 6], 4));
            Advance(system, 240);
            Check(system.Cars.All(c => c.Floor == c.StandbyFloor && c.State == CarState.Idle && !c.Returning),
                "Cars should wait on their own floors without door cycles.");
            Check(!system.CanReach(0, x, 1, x) && system.PublicTripSeconds(0, x, 6, x) == 26,
                "The route estimate charged for an unrequested intermediate stop.");
            var route = system.DiagnoseRoute(2, x, 4, x);
            Check(route.Route.Count(leg => leg.Kind == RouteKind.Elevator) == 2,
                "No single lane serves both endpoints.");
            Pass(system.RequestJourney(1, 2, x, 4, x));
            Advance(system, 245);
            Check(system.JourneyFor(1) is { State: JourneyState.Riding, CarId: 1 }, "Incorrect boarding lane.");
            system = Reload(world, system);
            Advance(system, 340);
            Check(system.JourneyFor(1) is { State: JourneyState.Arrived, TransferCount: 1 },
                "Passenger did not transfer to Car 2.");
            Pass(system.ConfigureCar(1, 1, [0, 2], 2));
            Pass(system.ConfigureCar(1, 2, [4, 6], 4));
            Check(!system.CanReach(2, x, 4, x) && !system.CanTravelStepFree(0, x, 6, x),
                "Disjoint stop lists offered a fictitious through trip.");
        }));

        cases.Add(("Standby: express call interrupts at next stop, preserves in-flight edits and reloads", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 15, 1, []));
            int[] stops = [0, 5, 10, 15];
            Pass(system.ConfigureCar(1, 1, stops, 15));
            Check(system.NearestArrival(0, x, 5, x, TransportActivity.Public)?.ToFloor == 5 &&
                system.PublicTripSeconds(0, x, 10, x) == 34, "New express landings are missing from routing.");
            Advance(system, 5);
            Check(system.Cars.Single() is { Returning: true, Floor: 0, TargetFloor: 5, RemainingTicks: 5 },
                "Standby must cover one served segment at normal speed.");
            Pass(system.ConfigureCar(1, 1, stops, null));
            Pass(system.RequestJourney(1, 5, x, 10, x));
            Advance(system, 8);
            Check(system.Cars.Single() is { Returning: true, TargetFloor: 5, RemainingTicks: 2, StandbyFloor: null } &&
                system.JourneyFor(1) is { State: JourneyState.Waiting, CarId: 1 }, "Lost a call or changed segment timing.");
            var copy = Reload(world, system);
            foreach (var run in new[] { system, copy })
            {
                Advance(run, 10);
                Check(run.Cars.Single() is { Returning: false, Floor: 5, State: CarState.Opening },
                    "Call did not interrupt the return at the next landing.");
                Advance(run, 20);
                var trip = run.Cars.Single();
                Pass(run.ConfigureCar(1, 1, stops, 15));
                Check(run.Cars.Single() is { State: CarState.Traveling, TargetFloor: 10, PassengerCount: 1 } car &&
                    car.RemainingTicks == trip.RemainingTicks && car.DrawFloor == trip.DrawFloor,
                    "Standby change interfered with a live trip.");
                Advance(run, 32);
                Check(run.JourneyFor(1)?.State == JourneyState.Arrived &&
                    run.Cars.Single() is { Returning: true, TargetFloor: 15, RemainingTicks: 10 },
                    "Car did not start a door-free return after unloading.");
                Advance(run, 42);
                Check(run.Cars.Single() is { State: CarState.Idle, Floor: 15, Returning: false }, "Incorrect standby.");
            }
            Check(Save(system) == Save(copy), "Return or occupied motion diverged after loading.");
        }));

        cases.Add(("Standby: legacy Hold, reversal, safe outage and resume use served levels", () =>
        {
            var (world, system) = Tower(new(1, x, 0, 7, [0, 2, 7], 4, 10, 2));
            Pass(system.ConfigureCar(1, 1, [0, 2, 7], 7));
            Advance(system, 8);
            Pass(system.ConfigureCar(1, 1, [0, 2, 7], null));
            system = Reload(world, system);
            Advance(system, 24);
            Check(system.Cars.Single() is { State: CarState.Idle, Floor: 2, Returning: false },
                "Hold did not end at the next landing.");
            Pass(system.ConfigureCar(1, 1, [0, 2, 7], 7));
            Advance(system, 50);
            Pass(system.ConfigureCar(1, 1, [0, 2, 7], 0));
            Advance(system, 74);
            Check(system.Cars.Single() is { Floor: 7, TargetFloor: 2, Returning: true, RemainingTicks: 50 },
                "Mid-return edit should take effect at F7 and reverse without opening doors.");
            Pass(system.SetBankOutOfService(1, true));
            system = Reload(world, system);
            Advance(system, 140);
            Check(system.Cars.Single() is { Floor: 2, State: CarState.OutOfService, Returning: false },
                "Disabled empty car did not land safely.");
            Pass(system.SetBankOutOfService(1, false));
            Advance(system, 160);
            Check(system.Cars.Single() is { State: CarState.Idle, Floor: 0 }, "Return did not resume.");
        }));

        cases.Add(("Standby: a transfer alighting in a later lane takes priority over an idle return", () =>
        {
            var (_, system) = Tower(new(1, x, 0, 4, [0, 2, 4], 4, 10, 2, AdditionalShafts: [new(2, x)]));
            Pass(system.ConfigureCar(1, 1, [0, 2], null));
            Pass(system.ConfigureCar(1, 2, [0, 4], 4));
            Advance(system, 40);
            Pass(system.RequestJourney(1, 4, x, 2, x));
            while (system.CurrentTick < 120 && system.Cars[1] is not { Floor: 0, State: CarState.Unloading })
                system.Step(system.CurrentTick + 1);
            Pass(system.ConfigureCar(1, 1, [0, 2], 2));
            system.Step(system.CurrentTick + 1);
            Check(system.JourneyFor(1) is { State: JourneyState.Waiting, CarId: null } &&
                system.Cars[0] is { State: CarState.Idle, Floor: 0 }, "An early lane left before taking the transfer.");
            Advance(system, 240);
            Check(system.JourneyFor(1) is { State: JourneyState.Arrived, TransferCount: 1 }, "Transfer failed.");
        }));

        cases.Add(("Service: suspended full car and queue replan at the next actual stop", () =>
        {
            var (world, system) = Tower(HighCapacityLift.Large.Definition(1, x, 0, 6, 2, []));
            Pass(system.ConfigureCar(1, 1, [0, 2, 6], 0));
            Pass(system.ConfigureCar(1, 2, [0, 2, 6], 6));
            for (int i = 1; i <= 56; i++) Pass(system.RequestJourney(i, 0, x, 6, x, patienceTicks: 6000));
            Advance(system, 8);
            Check(system.Cars.All(c => c.PassengerCount == 24) && system.Metrics.Waiting == 8,
                "Fixture requires two full cars and overflow.");
            Pass(system.SetCarOutOfService(1, 1, true));
            Advance(system, 10);
            Check(system.Cars[0] is { State: CarState.Traveling, PassengerCount: 24, TargetFloor: 2 } &&
                system.Journeys.All(j => j.State != JourneyState.Waiting || j.CarId == 2),
                "Suspension lost a rider or retained an assigned queue.");
            system = Reload(world, system);
            Advance(system, 24);
            Check(system.Cars[0] is { State: CarState.OutOfService, PassengerCount: 0, Floor: 2 },
                "The suspended car should finish its committed segment to F2.");
            Pass(system.ConfigureCar(1, 1, [2, 6], 2));
            Pass(system.SetCarOutOfService(1, 1, false));
            Advance(system, 200);
            Check(system.Journeys.All(j => j.State == JourneyState.Arrived), "Lost an overflow or diverted rider.");
        }));

        cases.Add(("Standby: a power cut completes just the current segment and waits for service", () =>
        {
            var (world, system) = Tower(HighCapacityLift.Large.Definition(1, x, 0, 6, 1, []));
            Pass(system.ConfigureCar(1, 1, [0, 2, 6], 6));
            Advance(system, 2);
            system.ApplyPower(system.Drives().ToHashSet());
            system = Reload(world, system);
            Advance(system, 5);
            Check(system.Cars.Single() is { Floor: 2, PowerLost: true, Returning: false, State: CarState.OutOfService },
                "Unpowered standby continued past the next stop.");
            system.ApplyPower(new HashSet<TransportSystem.Drive>());
            Advance(system, 15);
            Check(system.Cars.Single() is { Floor: 6, PowerLost: false, Returning: false, State: CarState.Idle },
                "Restored power did not resume the saved standby route.");
        }));

        cases.Add(("Workers: simultaneous per-lane calls and suspension match the serial transport snapshot", () =>
        {
            var model = HighCapacityLift.Large;
            var (world, system) = Tower(model.Definition(1, x, 0, 6, 2, []));
            Pass(system.InstallBank(model.Definition(2, 40, 0, 6, 2, [])));
            for (int i = 0; i < 96; i++)
            {
                int bay = i < 48 ? x : 40;
                Pass(system.RequestJourney(i + 1, 0, bay, i % 2 == 0 ? 2 : 4, bay, patienceTicks: 5000));
            }
            // Invalidate all queued paths, forcing the worker routing and
            // dispatch passes to consume the new stop patterns together.
            foreach (int id in new[] { 1, 2 })
            {
                Pass(system.ConfigureCar(id, 1, [0, 2, 6], 6));
                Pass(system.ConfigureCar(id, 2, [0, 4, 6], 0));
            }
            var parallel = Reload(world, system);
            static void Run(TransportSystem run)
            {
                Advance(run, 8);
                Check(run.Cars.All(c => c.PassengerCount == 24 &&
                    c.PassengerIds.All(id => (id % 2 == 1 ? 1 : 2) == c.CarId)), "Incorrect per-lane reservations.");
                Pass(run.SetCarOutOfService(2, 2, true));
                Advance(run, 20);
                Pass(run.SetCarOutOfService(2, 2, false));
                // Rerouted passengers may walk to the other bank and back.
                Advance(run, 240);
                Check(run.Journeys.All(j => j.State == JourneyState.Arrived), "Missing ride after worker dispatch.");
            }
            Run(system);
            using var pool = new TowerWorkerPool(4);
            pool.TryCoordinate(() => Run(parallel))!.GetAwaiter().GetResult();
            Check(Save(system) == Save(parallel), "Parallel queues, riders, or standby movements diverged.");
        }));
    }

    private static void Advance(TransportSystem system, int tick)
    {
        while (system.CurrentTick < tick) system.Step(system.CurrentTick + 1);
    }
    private static string Save(TransportSystem system) => JsonSerializer.Serialize(system.CaptureSnapshot());
    private static TransportSystem Reload(ConstructionWorld world, TransportSystem system) =>
        TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(system))!);
    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
