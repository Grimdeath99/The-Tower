using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class LiveDispatchCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        ConstructionWorld Floors(int top)
        {
            var w = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top; floor++) Pass(w.BuildFloor(floor));
            return w;
        }

        cases.Add(("Live dispatch: a remote local yields to a nearby express, with walks and saved queue priority", () =>
        {
            var world = Floors(8);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(new(1, 3, 0, 8, Enumerable.Range(0, 9).ToArray(), 4, 4, 2)));
            Pass(t.InstallBank(new(2, 8, 0, 8, [0, 8], 4, 3, 2, TypeId: "express")));
            Pass(t.ConfigureCar(1, 1, t.Cars[0].Stops, 8));
            Advance(t, 100);
            Check(t.Cars[0].Floor == 8 && t.Cars[0].State == CarState.Idle, "Local did not reach standby.");
            Pass(t.RequestJourney(1, 0, 3, 8, 3));
            Check(t.JourneyFor(1) is { State: JourneyState.Waiting, BankId: 1 }, "Expected a local hall request.");
            Advance(t, 101);
            var approach = t.JourneyFor(1)!;
            Check(approach is { State: JourneyState.Walking, X: 3, BankId: 2 } &&
                approach.RemainingRoute!.Select(l => l.Kind).SequenceEqual([RouteKind.Walk, RouteKind.Elevator, RouteKind.Walk]),
                "A direct express offer must include both walks.");
            Advance(t, 106);
            Check(t.JourneyFor(1) is { State: JourneyState.Waiting, X: 8, BankId: 2, WaitSinceTick: 100 },
                "The substitute car lost the original hall request.");
            var other = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            Advance(t, 170);
            Check(t.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 8, X: 3 } && t.Cars[0].Floor == 8,
                "The express ride did not return to the original exit or moved the standby car.");
            Pass(other.SetBankOutOfService(2, true));
            Advance(other, 112);
            Check(other.JourneyFor(1) is { State: JourneyState.Waiting, X: 3, BankId: 1, WaitSinceTick: 100 },
                "An express outage reset the queue or stranded the rider.");
            Advance(other, 210);
            Check(other.JourneyFor(1) is { State: JourneyState.Arrived, TotalWaitTicks: > 11 },
                "The replacement car did not deliver the rider.");
        }));

        cases.Add(("Live dispatch: empty intermediate floors do not penalize a car with more enabled stops", () =>
        {
            var t = new TransportSystem(Floors(8));
            Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, 3, 0, 7, 1, [], carsPerShaft: 2)));
            Pass(t.ConfigureCar(1, t.Cars[1].CarId, [0, 7], null));
            Pass(t.RequestJourney(52, 0, 3, 7, 3));
            Advance(t, 1);
            Check(t.JourneyFor(52) is { State: JourneyState.Waiting, CarId: 1 },
                "Two equivalent offers should use the first car.");
            Advance(t, 8);
            Check(t.Cars[0] is { State: CarState.Traveling, TargetFloor: 7, PassengerCount: 1 },
                "The local car should run directly to the requested floor.");
            Advance(t, 24);
            Check(t.JourneyFor(52)?.State == JourneyState.Arrived, "The direct trip should be finished.");
        }));

        cases.Add(("Live dispatch: saturated cars share additional calls in proportion to their capacities", () =>
        {
            var t = new TransportSystem(Floors(3));
            Pass(t.InstallBank(new(1, 3, 0, 3, [0, 1, 2, 3], 2, 2, 2)));
            Pass(t.InstallBank(new(2, 5, 0, 3, [0, 3], 6, 2, 2, TypeId: "express")));
            Pass(t.InstallBank(new(3, 7, 0, 3, [0, 3], 50, 1, 1, ServiceOnly: true)));
            for (int id = 40; id >= 1; id--) Pass(t.RequestJourney(id, 0, 3, 3, 3, patienceTicks: 5000));
            Advance(t, 1);
            Check(t.ManagedCars.Select(c => c.AssignedCount).SequenceEqual([10, 30, 0]),
                "Expected a 2:6 split including all committed approaches and no public access to the service bank.");
            Advance(t, 8);
            Check(t.Cars.SelectMany(c => c.PassengerIds).Order().SequenceEqual(Enumerable.Range(1, 8).Select(i => (long)i)),
                "Overflow stole an earlier caller's seat.");
            Advance(t, 800);
            Check(t.Metrics.WaitSampleCount == 40 && t.Journeys.All(j => j.State == JourneyState.Arrived),
                "A rider was lost or boarded twice.");
        }));

        cases.Add(("Live dispatch: both pickup and exit need a physical connection to the alternate bank", () =>
        {
            var world = new ConstructionWorld(catalog, 250_000_000, 7);
            Pass(world.BuildFloorSpan(1, 0, 28));
            Pass(world.BuildFloorSpan(2, 0, 10));
            Pass(world.BuildFloorSpan(2, 18, 28));
            var t = new TransportSystem(world);
            Pass(t.InstallBank(new(1, 7, 1, 2, [1, 2], 1)));
            Pass(t.InstallBank(new(2, 20, 1, 2, [1, 2], 12)));
            Pass(t.RequestJourney(77, 1, 7, 2, 7));
            Pass(t.RequestJourney(78, 1, 7, 2, 7));
            Advance(t, 1);
            Check(t.ManagedCars.Select(c => c.AssignedCount).SequenceEqual([2, 0]),
                "The alternate exit is in a disconnected wing.");
            Pass(t.SetBankOutOfService(1, true));
            Advance(t, 2);
            Check(t.Journeys.All(j => j.State == JourneyState.Unreachable),
                "A broken route cannot move callers across the gap.");
            Pass(world.BuildFloorSpan(2, 10, 18));
            Advance(t, 100);
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived), "Connecting the corridor did not restore service.");
        }));

        cases.Add(("Live dispatch: adding capacity preserves an actual seat reservation", () =>
        {
            var t = new TransportSystem(Floors(5));
            Pass(t.InstallBank(new(1, 3, 0, 5, [0, 5], 2)));
            Pass(t.RequestJourney(11, 5, 3, 0, 3));
            Advance(t, 1);
            Pass(t.AddCar(1, 2));
            Check(t.JourneyFor(11) is { CarId: 1, WaitSinceTick: 0 }, "A valid reservation was released.");
            Advance(t, 2);
            Check(t.JourneyFor(11) is { CarId: 1, WaitSinceTick: 0 }, "An unrelated new car stole the request.");
        }));

        cases.Add(("Live dispatch: parallel hall offers, reloading and tick order agree for distinct exits", () =>
        {
            var world = Floors(27);
            var t = new TransportSystem(world);
            var stops = Enumerable.Range(0, 28).ToArray();
            Pass(t.InstallBank(new(1, 3, 0, 27, stops, 4, 2, 2)));
            Pass(t.InstallBank(new(2, 9, 0, 27, stops, 8, 3, 2)));
            for (int id = 1; id <= 72; id++) Pass(t.RequestJourney(id, 0, 3, id % 26 + 1, 3, patienceTicks: 7000));
            var parallel = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            using var pool = new TowerWorkerPool(4);
            foreach (int tick in new[] { 1, 14, 224, 1200, 4800 })
            {
                Advance(t, tick);
                pool.TryCoordinate(() => Advance(parallel, tick))!.GetAwaiter().GetResult();
                Check(JsonSerializer.Serialize(t.CaptureSnapshot()) == JsonSerializer.Serialize(parallel.CaptureSnapshot()),
                    $"Dispatch diverged at {tick}.");
                parallel = TransportSystem.RestoreSnapshot(world, parallel.CaptureSnapshot());
            }
            Check(t.Metrics.WaitSampleCount == 72 && t.Journeys.All(j => j.State == JourneyState.Arrived),
                "The mixed routing wave lost a passenger.");
        }));
    }

    private static void Advance(TransportSystem t, int tick)
    {
        while (t.CurrentTick < tick) t.Step(t.CurrentTick + 1);
    }
    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
