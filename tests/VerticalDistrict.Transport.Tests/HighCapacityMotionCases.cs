using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

internal static class HighCapacityMotionCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        const int x = 4;
        (ConstructionWorld, TransportSystem) Tower(HighCapacityLift spec, int top = 5, int lanes = 1, params int[] intermediate)
        {
            var world = new ConstructionWorld(catalog, 2_000_000_000, 5);
            for (int i = 1; i <= top + 2; i++) Pass(world.BuildFloor(i));
            var system = new TransportSystem(world);
            Pass(system.InstallBank(spec.Definition(1, x, 0, top, lanes, intermediate)));
            return (world, system);
        }

        foreach (var spec in new[] { HighCapacityLift.Large, HighCapacityLift.ExpressLarge })
        {
            cases.Add(($"Large cars: {spec.Name} resumes a legacy departure and trip on the normal clock", () =>
            {
                var (world, system) = Tower(spec);
                Pass(system.RequestJourney(1, 0, x, 5, x));
                Until(system, () => system.Cars.Single().State == CarState.Closing);
                var snapshot = system.CaptureSnapshot();
                var bank = snapshot.Banks[0];
                var old = bank.Definition with { TravelTicksPerFloor = spec.Express ? 20 : 60, DoorTicks = spec.Express ? 180 : 120 };
                int next = old.Stops[1];
                foreach (var phase in new[] { CarState.Boarding, CarState.Traveling })
                {
                    bool moving = phase == CarState.Traveling;
                    int duration = moving ? next * old.TravelTicksPerFloor : old.DoorTicks;
                    var car = bank.Car with { State = phase, TargetFloor = next, Duration = duration, Timer = duration / 2 };
                    snapshot.Banks[0] = bank with { Definition = old, Car = car };
                    var restored = TransportSystem.RestoreSnapshot(world, snapshot);
                    var view = restored.Cars.Single();
                    Check(view.State == (moving ? CarState.Traveling : CarState.Closing) && view.PassengerCount == 1
                        && view.RemainingTicks == (moving ? next : 1) && view.DrawFloor == (moving ? next / 2.0 : 0),
                        "A legacy ride lost its rider or progress.");
                    restored = Reload(world, restored);
                    Advance(restored, 60);
                    Check(restored.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 5, TransferCount: 0 },
                        "A legacy passenger failed to finish a single ride.");
                }
            }));

            cases.Add(($"Large cars: {spec.Name} follows the tower's configured elevator clock", () =>
            {
                var (world, _) = Tower(spec);
                // A custom clock can coincide with the old model's timing.
                var rules = new TransportRuleset { DefaultTravelTicksPerFloor = spec.Express ? 3 : 60,
                    DefaultDoorTicks = spec.Express ? 4 : 120 };
                var system = new TransportSystem(world, rules);
                Pass(system.InstallBank(spec.Definition(1, x, 0, 5, 1, [2])));
                Pass(system.RequestJourney(1, 0, x, 5, x));
                Until(system, () => system.Cars.Single().State == CarState.Opening);
                system = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot(), rules);
                Check(system.Cars.Single().RemainingTicks == rules.DefaultDoorTicks, "Incorrect door duration.");
                Until(system, () => system.Cars.Single().State == CarState.Traveling);
                system = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot(), rules);
                Check(system.Cars.Single().RemainingTicks == (spec.Express ? 2 : 1) * rules.DefaultTravelTicksPerFloor
                    && system.NextPassengerStop(1, 1) == (5, true), "Unexpected first segment or passenger stop.");
                long departure = system.CurrentTick;
                Until(system, () => system.JourneyFor(1)?.State == JourneyState.Arrived);
                Check(system.CurrentTick - departure == 5 * rules.DefaultTravelTicksPerFloor + rules.DefaultDoorTicks + 1,
                    "An unused landing delayed the trip.");
                Pass(system.RemoveBank(1));
            }));

            cases.Add(($"Large cars: {spec.Capacity}-seat basement trip crosses a three-storey lobby and reloads", () =>
            {
                var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
                Pass(world.BuildLobby(0, 7, 17, 3));
                Pass(world.BuildFloor(-1));
                Pass(world.BuildFloorSpan(3, 7, 17));
                var system = new TransportSystem(world);
                var bank = spec.Definition(1, 10, -1, 3, 1, [0]) with
                {
                    Stops = [-1, 0, 3], Landings = [-1, 0, 3]
                };
                Pass(system.InstallBank(bank));
                Check(!system.CanReach(-1, 10, 1, 10), "A sealed lobby level became a usable stop.");
                Pass(system.RequestJourney(1, -1, 10, 3, 10));
                Until(system, () => system.Cars.Single() is { State: CarState.Traveling, DrawFloor: 2 });
                var car = system.Cars.Single();
                Check(car is { Floor: 0, TargetFloor: 3, PassengerCount: 1 } && system.NextPassengerStop(1, 1) == (3, true),
                    "The segment across the open atrium must run from the lobby to floor 3.");
                system = Reload(world, system);
                Until(system, () => system.JourneyFor(1)?.State == JourneyState.Arrived);
                Check(system.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 3 },
                    "The basement passenger did not reach the upper landing.");
                Pass(system.RequestJourney(2, 3, 10, -1, 10));
                Until(system, () => system.JourneyFor(2)?.State == JourneyState.Arrived);
                Check(system.JourneyFor(2) is { State: JourneyState.Arrived, Floor: -1 },
                    "The returning passenger did not reach B1.");
            }));

            cases.Add(($"Large cars: full {spec.Capacity}-seat ride, queue overflow and restore at both phases", () =>
            {
                var (world, system) = Tower(spec);
                var ordinary = new TransportSystem(world);
                Pass(ordinary.InstallBank(new(1, x, 0, 5, [0, 5])));
                Check(system.PublicTripSeconds(0, x, 5, x) == ordinary.PublicTripSeconds(0, x, 5, x),
                    "Empty intermediate floors inflated the trip estimate.");
                Pass(ordinary.RequestJourney(1, 0, x, 5, x));
                for (int i = 1; i <= spec.Capacity + 1; i++)
                    Pass(system.RequestJourney(i, 0, x, 5, x));
                TransportSystem? copy = null;
                long boardingTick = 0;
                bool loaded = false, inFlight = false;
                while (ordinary.CurrentTick < 60 && ordinary.JourneyFor(1)?.State != JourneyState.Arrived)
                {
                    ordinary.Step(ordinary.CurrentTick + 1);
                    system.Step(system.CurrentTick + 1);
                    if (copy != null)
                    {
                        copy.Step(copy.CurrentTick + 1);
                        Check(Save(system) == Save(copy), "Door or travel timer diverged on reload.");
                    }
                    var car = system.Cars.Single();
                    var normal = ordinary.Cars.Single();
                    Check(car.State == normal.State && Math.Abs(car.DrawFloor - normal.DrawFloor) < 1e-9 &&
                        (car.State == CarState.Traveling ? system.NextPassengerStop(1, 1) == (normal.TargetFloor, true) :
                            car.RemainingTicks == normal.RemainingTicks),
                        $"Unexpected movement or door phase at tick {system.CurrentTick}.");
                    if (!loaded && car.State == CarState.Closing)
                    {
                        Check(car.PassengerCount == spec.Capacity && system.Metrics.Waiting == 1, "Incorrect initial loading.");
                        boardingTick = system.CurrentTick;
                        loaded = true;
                        copy = Reload(world, system);
                    }
                    if (!inFlight && car is { State: CarState.Traveling, DrawFloor: > 0, TargetFloor: 5 })
                    {
                        Check(system.Metrics.Riding == spec.Capacity && system.Metrics.Waiting == 1, "Lost a rider or call.");
                        inFlight = true;
                        copy = Reload(world, system);
                    }
                }
                Check(system.Journeys.Count(j => j.State == JourneyState.Arrived) == spec.Capacity &&
                    system.Metrics.Waiting == 1 && system.Metrics.Riding == 0 && loaded && inFlight,
                    "Passenger identity, arrival time or save continuation changed.");
                var definition = system.Banks.Single().Definition;
                Check(HighCapacityTiming.TripTicks(definition, 0, 5) == system.CurrentTick - boardingTick
                    && HighCapacityTiming.TripTicks(definition, 0, 5, 14_400) == 5
                    && HighCapacityTiming.TripTicks(definition, 5, 0, 1) == 4,
                    "The direct ride estimate must count travel, both doors and alighting once.");
                Advance(system, 100);
                Check(system.Journeys.All(j => j.State == JourneyState.Arrived), "Overflow never reached the destination.");
            }));

            cases.Add(($"Large cars: {spec.Name} collects a same-direction call and skips unused stops", () =>
            {
                var (_, system) = Tower(spec, 15, 1, 5, 10);
                Pass(system.RequestJourney(1, 0, x, 15, x));
                Until(system, () => system.Cars.Single().PassengerCount == 1);
                Pass(system.RequestJourney(2, 5, x, 15, x));
                Until(system, () => system.Cars.Single().State == CarState.Traveling);
                Check(system.NextPassengerStop(1, 1) == (5, false), "A waiting passenger was bypassed.");
                Until(system, () => system.Cars.Single().PassengerCount == 2);
                Until(system, () => system.Cars.Single().State == CarState.Traveling);
                Check(system.Cars.Single().Floor == 5 && system.NextPassengerStop(1, 1) == (15, true),
                    "The car planned a stop at an unused landing.");
                Advance(system, 100);
                Check(system.Journeys.All(j => j.State == JourneyState.Arrived), "An en-route pickup lost a rider.");
            }));

            cases.Add(($"Large cars: {spec.Name} releases a withdrawn stop while a rider approaches another shaft", () =>
            {
                var (world, system) = Tower(spec, 5, 2, 2);
                for (int id = 1; id <= spec.Capacity + 1; id++) Pass(system.RequestJourney(id, 0, x, 5, x));
                Advance(system, 1);
                var walker = system.Journeys.Single(j => j.State == JourneyState.Walking && j.CarId == 2);
                var bank = system.Banks.Single().Definition;
                Pass(system.ConfigureBank(bank with { Stops = [2, 5] }));
                Check(system.JourneyFor(walker.PersonId) is { State: JourneyState.Walking, CarId: null },
                    "A withdrawn stop retained its pickup or interrupted the walk.");
                system = Reload(world, system);
                Advance(system, 12);
                Check(system.Metrics.Riding == 0, "A car collected a rider at a disabled stop.");
                Pass(system.ConfigureBank(bank));
                Advance(system, 100);
                Check(system.Journeys.All(j => j.State == JourneyState.Arrived), "Reopening the floor stranded a caller.");
            }));

            cases.Add(($"Large cars: all four {spec.Capacity}-seat lanes fill without double assignment", () =>
            {
                var (world, system) = Tower(spec, lanes: 4);
                for (int i = 1; i <= spec.Capacity * 4 + 1; i++)
                    Pass(system.RequestJourney(i, 0, x, 5, x));
                Until(system, () => system.Metrics.Riding == spec.Capacity * 4);
                var cars = system.Cars;
                Check(cars.Count == 4 && cars.All(c => c.PassengerCount == spec.Capacity)
                    && cars.SelectMany(c => c.PassengerIds).Distinct().Count() == spec.Capacity * 4
                    && system.Metrics.Waiting == 1 && cars.Select(c => c.X).Distinct().Count() == 4,
                    "Expected independently boarding cars, distinct riders and one remaining queue entry.");
                Check(!system.AddCar(1, 5).Success && !system.RemoveCar(1, 2).Success, "Generic fleet edit accepted.");
                var copy = Reload(world, system);
                Advance(copy, 150);
                Check(copy.Journeys.All(j => j.State == JourneyState.Arrived), "A parallel lane stranded a rider.");
            }));
        }

        cases.Add(("Large cars: F248 direct flight, long-distance recall and reload", () =>
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int i = 1; i <= 249; i++) Pass(world.BuildFloorSpan(i, 0, 40));
            var system = new TransportSystem(world);
            Pass(system.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 248, 1, [])));
            Pass(system.RequestJourney(1, 0, x, 248, x));
            Until(system, () => system.Cars.Single().DrawFloor == 124);
            system = Reload(world, system);
            Check(system.Cars.Single() is { Floor: 0, TargetFloor: 248, RemainingTicks: 248 },
                "The full-height travel timer was truncated.");
            Until(system, () => system.Cars.Single() is { State: CarState.Idle, Floor: 248 });
            Check(system.JourneyFor(1)?.State == JourneyState.Arrived, "The first passenger never reached F248.");
            Pass(system.RequestJourney(2, 0, x, 248, x, patienceTicks: 1000));
            system.Step(system.CurrentTick + 1);
            Check(system.Cars.Single() is { State: CarState.Traveling, Floor: 248, TargetFloor: 0, PassengerCount: 0 },
                "A remote pickup opened doors on the empty floor.");
            system = Reload(world, system);
            Until(system, () => system.JourneyFor(2)?.State == JourneyState.Riding);
            Check(system.Metrics.Riding == 1 && system.Cars.Single().Floor == 0, "Pickup failed on return to G.");
            Until(system, () => system.JourneyFor(2)?.State == JourneyState.Arrived);
            Check(system.Metrics.AbandonedTrips == 0, "A caller gave up during the full-height recall.");
        }));

        cases.Add(("Large cars: boarding outage redirects to a separate lane without duplicating a rider", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge, lanes: 2);
            Pass(system.RequestJourney(1, 0, x, 5, x));
            Advance(system, 5);
            Check(system.Cars[0].PassengerCount == 1, "The single rider should start in the nearest lane.");
            Pass(system.SetCarOutOfService(1, 1, true));
            Check(system.Metrics.Riding == 0 && system.JourneyFor(1)?.Floor == 0,
                "The rerouted person should still be at the initial landing.");
            Until(system, () => system.JourneyFor(1)?.State == JourneyState.Walking);
            Check(system.JourneyFor(1) is { State: JourneyState.Walking, CarId: 2 }, "No physical approach to the active lane.");
            system = Reload(world, system);
            Advance(system, 300);
            Check(system.JourneyFor(1)?.State == JourneyState.Arrived && system.Metrics.Riding == 0
                && system.Metrics.Waiting == 0, "Rerouted rider did not complete their trip.");
        }));

        cases.Add(("Large cars: reject malformed door and travel timers, bypass targets and reversed direction", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge, 10, 1, 5);
            Pass(system.RequestJourney(1, 0, x, 10, x));
            void Reject(CarSnapshot invalid)
            {
                var snapshot = system.CaptureSnapshot();
                snapshot.Banks[0] = snapshot.Banks[0] with { Car = invalid };
                try { TransportSystem.RestoreSnapshot(world, snapshot); }
                catch (ArgumentException) { return; }
                throw new Exception("Invalid high-capacity segment was accepted.");
            }
            Until(system, () => system.Cars.Single().State == CarState.Closing);
            var door = system.CaptureSnapshot().Banks[0].Car;
            Reject(door with { Duration = door.Duration + 1 });
            Until(system, () => system.Cars.Single().State == CarState.Traveling);
            var trip = system.CaptureSnapshot().Banks[0].Car;
            Reject(trip with { Duration = trip.Duration + 1 });
            Reject(trip with { TargetFloor = 3, Timer = 6, Duration = 6 });
            Reject(trip with { Timer = 0 });
            Reject(trip with { Direction = -1 });
        }));

        cases.Add(("Large cars: express bypasses, intermediate drop-off and local transfer", () =>
        {
            var (_, system) = Tower(HighCapacityLift.ExpressLarge, 10, 1, 5);
            Check(!system.CanReach(0, x, 1, x), "An express created a door on a bypassed floor.");
            Pass(system.InstallBank(new(2, 12, 10, 12, [10, 11, 12])));
            Pass(system.RequestJourney(1, 0, x, 5, x));
            Pass(system.RequestJourney(2, 0, x, 10, x));
            Pass(system.RequestJourney(3, 0, x, 12, 12, patienceTicks: 1800));
            Until(system, () => system.Cars.First() is { Floor: 5, State: CarState.Unloading });
            Check(system.Metrics.Riding == 3, "A rider left before the doors opened.");
            system.Step(system.CurrentTick + 1);
            Check(system.JourneyFor(1)?.State == JourneyState.Arrived &&
                system.Cars.First().State == CarState.Boarding && system.Metrics.Riding == 2,
                "Alighting and through passengers disagree at the intermediate stop.");
            Until(system, () => system.JourneyFor(2)?.State == JourneyState.Arrived);
            Check(system.JourneyFor(3)?.State == JourneyState.Walking, "The transfer walk was mistimed.");
            Advance(system, 100);
            Check(system.JourneyFor(3) is { State: JourneyState.Arrived, TransferCount: 1 },
                "Intermediate stops counted as transfers or rider did not reach local car.");
        }));

        cases.Add(("Large cars: disable at doors or in flight, replan at the actual served stop", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge, 10, 1, 5);
            Pass(system.RequestJourney(1, 0, x, 10, x));
            Until(system, () => system.Metrics.Riding == 1);
            Pass(system.SetCarOutOfService(1, 1, true));
            Check(system.JourneyFor(1) is { Floor: 0, State: JourneyState.Unreachable } && system.Metrics.Riding == 0,
                "Boarding riders must be released immediately.");
            system = Reload(world, system);
            Pass(system.SetCarOutOfService(1, 1, false));
            Pass(system.RequestJourney(2, 0, x, 5, x));
            Until(system, () => system.Cars.Single().State == CarState.Traveling);
            Pass(system.SetBankOutOfService(1, true));
            Check(system.Metrics.Riding == 2 && system.Cars.Single().TargetFloor == 5,
                "A rider left in the middle of a segment.");
            system = Reload(world, system);
            Until(system, () => system.Cars.Single().State == CarState.OutOfService);
            Check(system.JourneyFor(1) is { Floor: 5, State: JourneyState.Unreachable } && system.Metrics.Riding == 0,
                "Outage must leave a stranded rider at the next actual landing.");
            Pass(system.SetBankOutOfService(1, false));
            Advance(system, 100);
            Check(system.Journeys.All(j => j.State == JourneyState.Arrived), "The released riders never replanned.");
        }));
    }

    private static void Advance(TransportSystem system, int tick)
    {
        while (system.CurrentTick < tick) system.Step(system.CurrentTick + 1);
    }
    private static void Until(TransportSystem system, Func<bool> done)
    {
        long limit = system.CurrentTick + 1000;
        while (!done() && system.CurrentTick < limit) system.Step(system.CurrentTick + 1);
        Check(done(), $"Expected motion phase was never reached at tick {system.CurrentTick}.");
    }
    private static string Save(TransportSystem system) => JsonSerializer.Serialize(system.CaptureSnapshot());
    private static TransportSystem Reload(ConstructionWorld world, TransportSystem system) =>
        TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(system))!);
    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
