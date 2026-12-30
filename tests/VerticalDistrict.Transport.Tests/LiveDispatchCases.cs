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
            Check(t.Cars[0] is { State: CarState.Traveling, TargetFloor: 1, PassengerCount: 1 }
                && t.NextPassengerStop(1, 1) == (7, true), "The next physical landing and passenger stop disagree.");
            Advance(t, 24);
            Check(t.JourneyFor(52)?.State == JourneyState.Arrived, "The direct trip should be finished.");
        }));

        cases.Add(("Live dispatch: four adjacent segments and one departure pause take ten ticks", () =>
        {
            var world = Floors(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, 3, 0, 4, 1, [])));
            Pass(t.RequestJourney(1, 0, 3, 4, 3));
            Advance(t, 5);
            long boarded = t.CurrentTick;
            Check(t.Cars[0] is { State: CarState.Closing, RemainingTicks: 2, PassengerCount: 1 },
                "The first passenger must start the timed departure pause.");
            Pass(t.RequestJourney(2, 0, 3, 4, 3));
            Advance(t, 6);
            Check(t.Cars[0] is { State: CarState.Closing, RemainingTicks: 1, PassengerCount: 2 },
                "A late passenger restarted the departure timer or missed the car.");
            for (int floor = 0; floor < 4; floor++)
            {
                Advance(t, 7 + floor * 2);
                var car = t.Cars[0];
                Check(car is { State: CarState.Traveling, RemainingTicks: 2, PassengerCount: 2 } &&
                    car.Floor == floor && car.TargetFloor == floor + 1 && t.NextPassengerStop(1, 1) == (4, true),
                    $"Unexpected dwell, segment or drop-off over floor {floor}.");
                if (floor == 2) t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            }
            Advance(t, 15);
            Check(t.CurrentTick - boarded == 10 && t.Cars[0] is { Floor: 4, State: CarState.Opening },
                "Passenger arrival should take one two-tick departure pause and four two-tick segments.");
            Advance(t, 18);
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived), "Passengers did not unload at the destination.");
        }));

        cases.Add(("Live dispatch: a moving car collects a new compatible call and leaves the opposite direction waiting", () =>
        {
            var t = new TransportSystem(Floors(6));
            Pass(t.InstallBank(new(1, 3, 0, 6, [0, 1, 2, 3, 4, 5, 6], 2)));
            Pass(t.RequestJourney(1, 0, 3, 6, 3));
            Advance(t, 8);
            Check(t.NextPassengerStop(1, 1) == (6, true), "Expected a direct ride.");
            Pass(t.RequestJourney(2, 3, 3, 0, 3));
            Pass(t.RequestJourney(3, 3, 3, 5, 3));
            Advance(t, 9);
            Check(t.NextPassengerStop(1, 1) == (3, false), "The nearer pickup was missed.");
            Advance(t, 17);
            Check(t.Cars[0].PassengerIds.SequenceEqual([1L, 3L]) && t.NextPassengerStop(1, 1) == (5, true)
                && t.JourneyFor(2)?.State == JourneyState.Waiting, "An opposite-direction pickup displaced a rider.");
            Advance(t, 90);
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived), "The down call was lost.");
        }));

        cases.Add(("Live dispatch: en-route boarding reserves the oldest seat and reuses an alighting seat", () =>
        {
            var t = new TransportSystem(Floors(6));
            Pass(t.InstallBank(new(1, 3, 0, 6, [0, 1, 2, 3, 4, 5, 6], 2)));
            Pass(t.RequestJourney(9, 4, 3, 6, 3));
            Advance(t, 1);
            Pass(t.RequestJourney(1, 1, 3, 5, 3));
            Pass(t.RequestJourney(2, 1, 3, 5, 3));
            Pass(t.RequestJourney(3, 1, 3, 4, 3));
            Advance(t, 7);
            Check(t.Cars[0].PassengerIds.SequenceEqual([1L, 3L]) && t.JourneyFor(2)?.State == JourneyState.Waiting,
                "A through passenger took the reserved seat or a compatible short trip was missed.");
            Advance(t, 19);
            Check(t.JourneyFor(3)?.State == JourneyState.Arrived && t.Cars[0].PassengerIds.SequenceEqual([1L, 9L]),
                "The oldest caller did not board after the shorter ride ended.");
            Advance(t, 90);
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived), "The deferred trip did not finish.");
        }));

        cases.Add(("Live dispatch: a long approach walk does not park an occupied car", () =>
        {
            var world = Floors(6);
            var t = new TransportSystem(world);
            int[] stops = [0, 1, 2, 3, 4, 5, 6];
            Pass(t.InstallBank(new(1, 1, 0, 6, stops, 1)));
            Pass(t.InstallBank(new(2, 12, 0, 6, stops, 4)));
            Pass(t.RequestJourney(1, 0, 1, 6, 1));
            Pass(t.RequestJourney(2, 0, 12, 6, 12));
            Advance(t, 8);
            Pass(t.RequestJourney(3, 2, 1, 6, 1));
            Pass(t.RequestJourney(4, 2, 12, 6, 12));
            Advance(t, 15);
            Check(t.JourneyFor(3) is { State: JourneyState.Walking, BankId: 2 } &&
                t.Cars[1].PassengerIds.SequenceEqual([2L, 4L]), "An approaching caller blocked the current trip.");
            t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            Advance(t, 100);
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived), "The approach reservation was lost.");
        }));

        cases.Add(("Live dispatch: a better same-shaft car takes the call without changing its age", () =>
        {
            var t = new TransportSystem(Floors(6));
            Pass(t.InstallBank(new(1, 3, 0, 6, [0, 2, 4, 6], 2, AdditionalShafts: [new(2, 3)])));
            Pass(t.ConfigureCar(1, 2, [0, 2, 4, 6], 4));
            Advance(t, 9);
            Pass(t.SetCarOutOfService(1, 2, true));
            Pass(t.RequestJourney(1, 4, 3, 6, 3));
            Advance(t, 10);
            Check(t.JourneyFor(1) is { CarId: 1, WaitSinceTick: 9 }, "The remote car did not take the request.");
            Pass(t.SetCarOutOfService(1, 2, false));
            Advance(t, 11);
            Check(t.JourneyFor(1) is { State: JourneyState.Waiting, CarId: 2, WaitSinceTick: 9, X: 3 },
                "The passenger missed the closer car or lost their queue age.");
            Advance(t, 14);
            Check(t.Cars[0] is { State: CarState.Idle, Floor: 2 }, "A withdrawn call opened empty doors.");
            Advance(t, 35);
            Check(t.JourneyFor(1) is { State: JourneyState.Arrived, TotalWaitTicks: 6 }, "The wait was not counted once.");
        }));

        cases.Add(("Live dispatch: an older direct-flight save preserves its rider, progress and remaining distance", () =>
        {
            var world = Floors(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, 3, 0, 4, 1, [])));
            Pass(t.RequestJourney(1, 0, 3, 4, 3));
            Advance(t, 8);
            var snapshot = t.CaptureSnapshot();
            var bank = snapshot.Banks[0];
            // Before adjacent segments, the entire run was one travel timer.
            snapshot.Banks[0] = bank with { Car = bank.Car with { TargetFloor = 4, Duration = 8, Timer = 7 } };
            t = TransportSystem.RestoreSnapshot(world, snapshot);
            Check(t.Cars[0] is { DrawFloor: 0.5, PassengerCount: 1 } && t.NextPassengerStop(1, 1) == (4, true),
                "A saved rider's position or destination changed.");
            Advance(t, 18);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived, "The old trip did not finish on time.");
            Pass(t.RequestJourney(2, 4, 3, 0, 3));
            Advance(t, 21);
            Check(t.Cars[0] is { State: CarState.Traveling, Floor: 4, TargetFloor: 3 } && t.NextPassengerStop(1, 1) == (0, true),
                "A restored car did not use the new dispatch rules on departure.");
        }));

        cases.Add(("Live dispatch: power loss releases a boarding rider now and a moving rider at the next landing", () =>
        {
            foreach (int tick in new[] { 5, 8 })
            {
                var world = Floors(5);
                var t = new TransportSystem(world);
                Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, 3, 0, 4, 1, [])));
                Pass(t.RequestJourney(1, 0, 3, 4, 3));
                Advance(t, tick);
                t.ApplyPower(t.Drives().ToHashSet());
                if (tick == 8) Check(t.Cars[0] is { State: CarState.Traveling, PassengerCount: 1, PowerLost: true }
                    && t.NextPassengerStop(1, 1) == (1, true), "A rider was released between landings.");
                else Check(t.Cars[0] is { Floor: 0, State: CarState.OutOfService, PassengerCount: 0 },
                    "A boarding passenger was trapped in a disabled car.");
                t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
                Advance(t, 11);
                Check(t.JourneyFor(1) is { State: JourneyState.Unreachable } stranded && stranded.Floor == (tick == 5 ? 0 : 1)
                    && t.Cars[0].PassengerCount == 0, "The rider did not wait at the safe landing.");
                t.ApplyPower(new HashSet<TransportSystem.Drive>());
                Advance(t, 42);
                Check(t.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 4 }, "Service restoration lost a rider.");
            }
        }));

        cases.Add(("Live dispatch: scheduling off finishes the current ride without taking new calls", () =>
        {
            var world = Floors(5);
            const int origin = 11 * 3600 - 8;
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, 3, 0, 4, 1, [])));
            Pass(t.ConfigureCar(1, 1, [0, 1, 2, 3, 4], null, serviceSchedule: new(true, false, true, true)));
            Pass(t.RequestJourney(1, 0, 3, 4, 3));
            Advance(t, 6);
            Pass(t.RequestJourney(2, 2, 3, 4, 3));
            Advance(t, 7);
            Check(t.NextPassengerStop(1, 1) == (2, false), "The intermediate call was not accepted in service hours.");
            Advance(t, 8);
            Check(t.Cars[0] is { ScheduledOff: true, PassengerCount: 1 } && t.NextPassengerStop(1, 1) == (4, true),
                "An off-duty car kept a new call or lost its current rider.");
            t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot(), clockOriginSeconds: origin);
            Advance(t, 24);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived && t.JourneyFor(2) is
                { State: JourneyState.Waiting, WaitSinceTick: 6, CarId: null } && t.Metrics.WaitSampleCount == 1,
                "Draining the car interrupted a ride or took an unscheduled passenger.");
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
