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
                int total = spec.Express ? 440 : 480;
                Check(system.PublicTripSeconds(-1, 10, 3, 10) == total && !system.CanReach(-1, 10, 1, 10),
                    "A sealed lobby level became a usable stop or added a departure dwell.");
                Pass(system.RequestJourney(1, -1, 10, 3, 10));
                Advance(system, total - spec.TravelTicksPerFloor);
                var car = system.Cars.Single();
                Check(car is { State: CarState.Traveling, Floor: 0, TargetFloor: 3, PassengerCount: 1 }
                    && Math.Abs(car.DrawFloor - 2) < .001, "A car stopped in the open atrium.");
                system = Reload(world, system);
                Advance(system, total);
                Check(system.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 3 },
                    "The basement passenger did not reach the upper landing.");
                Pass(system.RequestJourney(2, 3, 10, -1, 10));
                Advance(system, 2 * total);
                Check(system.JourneyFor(2) is { State: JourneyState.Arrived, Floor: -1 },
                    "The returning passenger did not reach B1.");
            }));

            cases.Add(($"Large cars: full {spec.Capacity}-seat ride, queue overflow and restore at both phases", () =>
            {
                var (world, system) = Tower(spec);
                int elapsed = spec.Express ? 280 : 900;
                var definition = system.Banks.Single().Definition;
                Check(system.PublicTripSeconds(0, x, 5, x) == elapsed, "Route quote disagrees with profile.");
                Check(HighCapacityTiming.TripTicks(definition, 0, 5, 14_400) == (spec.Express ? 47 : 150),
                    "Reference clock must round each departure and segment separately.");
                Check(HighCapacityTiming.TripTicks(definition, 5, 0, 1) == (spec.Express ? 2 : 10),
                    "Short-day phases must each cost at least one tick.");
                for (int i = 1; i <= spec.Capacity + 1; i++)
                    Pass(system.RequestJourney(i, 0, x, 5, x));
                Advance(system, 1);
                var car = system.Cars.Single();
                Check(car.State == CarState.Boarding && car.PassengerCount == spec.Capacity &&
                    car.RemainingTicks == spec.DoorTicks - 1 && system.Metrics.Waiting == 1, "Incorrect initial loading.");
                var copy = Reload(world, system);
                Advance(system, spec.DoorTicks + 10);
                Advance(copy, spec.DoorTicks + 10);
                Check(Save(system) == Save(copy), "Door timer did not resume deterministically.");
                car = system.Cars.Single();
                Check(car.State == CarState.Traveling && car.DrawFloor > 0 && car.DrawFloor < car.TargetFloor &&
                    car.TargetFloor == (spec.Express ? 5 : 1), "First leg must end at the next served floor.");
                copy = Reload(world, system);
                Advance(system, elapsed - 1);
                Advance(copy, elapsed - 1);
                Check(system.Metrics.Riding == spec.Capacity && system.Metrics.Waiting == 1, "Premature alighting or lost queue.");
                Advance(system, elapsed);
                Advance(copy, elapsed);
                Check(system.Journeys.Count(j => j.State == JourneyState.Arrived) == spec.Capacity &&
                    system.Metrics.Waiting == 1 && system.Metrics.Riding == 0 && Save(copy) == Save(system),
                    "Passenger identity, arrival time or save continuation changed.");
                Advance(system, elapsed * 3);
                Check(system.Journeys.All(j => j.State == JourneyState.Arrived), "Overflow never reached the destination.");
            }));

            cases.Add(($"Large cars: all four {spec.Capacity}-seat lanes fill without double assignment", () =>
            {
                var (world, system) = Tower(spec, lanes: 4);
                for (int i = 1; i <= spec.Capacity * 4 + 1; i++)
                    Pass(system.RequestJourney(i, 0, x, 5, x));
                Advance(system, 20);
                var cars = system.Cars;
                Check(cars.Count == 4 && cars.All(c => c.PassengerCount == spec.Capacity)
                    && cars.SelectMany(c => c.PassengerIds).Distinct().Count() == spec.Capacity * 4
                    && system.Metrics.Waiting == 1 && cars.Select(c => c.RemainingTicks).Distinct().Count() == 4,
                    "Expected independently boarding cars, distinct riders and one remaining queue entry.");
                Check(!system.AddCar(1, 5).Success && !system.RemoveCar(1, 2).Success, "Generic fleet edit accepted.");
                var copy = Reload(world, system);
                Advance(copy, 4_000);
                Check(copy.Journeys.All(j => j.State == JourneyState.Arrived), "A parallel lane stranded a rider.");
            }));
        }

        cases.Add(("Large cars: F248 parked return dwell, long flight reload and default patience", () =>
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int i = 1; i <= 249; i++) Pass(world.BuildFloorSpan(i, 0, 40));
            var system = new TransportSystem(world);
            Pass(system.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 248, 1, [])));
            Pass(system.RequestJourney(1, 0, x, 248, x));
            Advance(system, 500);
            system = Reload(world, system);
            Check(system.Cars.Single() is { Floor: 0, TargetFloor: 248, RemainingTicks: 4640 },
                "The full-height travel timer was truncated.");
            Advance(system, 5140);
            Check(system.Cars.Single() is { State: CarState.Idle, Floor: 248 } &&
                system.JourneyFor(1)?.State == JourneyState.Arrived, "The car did not park at F248.");
            Pass(system.RequestJourney(2, 0, x, 248, x));
            Advance(system, 5319);
            Check(system.Cars.Single() is { State: CarState.Boarding, Floor: 248, RemainingTicks: 1, PassengerCount: 0 },
                "A car recalled from a remote floor skipped its departure dwell.");
            Advance(system, 6000);
            var caller = system.JourneyFor(2)!;
            Check(caller.State == JourneyState.Waiting && caller.PatienceTicks > 5140 &&
                system.CaptureSnapshot().Journeys.Single(j => j.PersonId == 2).PatienceTicks == 300,
                "The temporary return allowance must protect the call without rewriting passenger patience.");
            system = Reload(world, system);
            Advance(system, 10_280);
            Check(system.Metrics.Riding == 1 && system.Cars.Single().Floor == 0, "Pickup failed on return to G.");
            Advance(system, 15_420);
            Check(system.JourneyFor(2)?.State == JourneyState.Arrived && system.Metrics.AbandonedTrips == 0,
                "A normal caller gave up before a full-height express could return.");
        }));

        cases.Add(("Large cars: boarding outage redirects to a separate lane without duplicating a rider", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge, lanes: 2);
            Pass(system.RequestJourney(1, 0, x, 5, x));
            Advance(system, 5);
            Check(system.Cars[0].PassengerCount == 1, "The single rider should start in the nearest lane.");
            Pass(system.SetCarOutOfService(1, 1, true));
            Check(system.Metrics.Riding == 0 && system.JourneyFor(1)?.State == JourneyState.Waiting,
                "The rerouted person should be waiting at the initial landing.");
            Advance(system, 7);
            Check(system.JourneyFor(1) is { State: JourneyState.Walking, CarId: 2 }, "No physical approach to the active lane.");
            system = Reload(world, system);
            Advance(system, 300);
            Check(system.JourneyFor(1)?.State == JourneyState.Arrived && system.Metrics.Riding == 0
                && system.Metrics.Waiting == 0, "Rerouted rider did not complete their trip.");
        }));

        cases.Add(("Large cars: reject malformed door timers, bypass targets and skipped served stops", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge, 10, 1, 5);
            Pass(system.RequestJourney(1, 0, x, 10, x));
            Advance(system, 20);
            var snapshot = system.CaptureSnapshot();
            var bank = snapshot.Banks[0];
            foreach (var invalid in new[] { bank.Car with { Duration = 181 }, bank.Car with { TargetFloor = 3 },
                bank.Car with { TargetFloor = 10 }, bank.Car with { Direction = -1 } })
            {
                snapshot.Banks[0] = bank with { Car = invalid };
                try { TransportSystem.RestoreSnapshot(world, snapshot); }
                catch (ArgumentException) { continue; }
                throw new Exception("Invalid high-capacity segment was accepted.");
            }
        }));

        cases.Add(("Large cars: express skips, intermediate dwell, immediate alighting and local transfer", () =>
        {
            var (_, system) = Tower(HighCapacityLift.ExpressLarge, 10, 1, 5);
            Check(!system.CanReach(0, x, 1, x), "An express created a door on a bypassed floor.");
            Pass(system.InstallBank(new(2, 12, 10, 12, [10, 11, 12])));
            Pass(system.RequestJourney(1, 0, x, 5, x));
            Pass(system.RequestJourney(2, 0, x, 10, x));
            Pass(system.RequestJourney(3, 0, x, 12, 12, patienceTicks: 1800));
            Check(system.PublicTripSeconds(0, x, 10, x) == 560, "Express transfer dwell missing from route quote.");
            Advance(system, 280);
            Check(system.JourneyFor(1)?.State == JourneyState.Arrived &&
                system.Cars.First().State == CarState.Boarding && system.Metrics.Riding == 2,
                "Alighting and through passengers disagree at the intermediate stop.");
            Advance(system, 560);
            Check(system.JourneyFor(2)?.State == JourneyState.Arrived && system.JourneyFor(3)?.State == JourneyState.Walking,
                "Intermediate dwell or transfer arrival was mistimed.");
            Advance(system, 650);
            Check(system.JourneyFor(3) is { State: JourneyState.Arrived, TransferCount: 1 },
                "Intermediate stops counted as transfers or rider did not reach local car.");
        }));

        cases.Add(("Large cars: disable at doors or in flight, replan at the actual served stop", () =>
        {
            var (world, system) = Tower(HighCapacityLift.ExpressLarge, 10, 1, 5);
            Pass(system.RequestJourney(1, 0, x, 10, x));
            Advance(system, 20);
            Pass(system.SetCarOutOfService(1, 1, true));
            Check(system.JourneyFor(1) is { Floor: 0, State: JourneyState.Unreachable } && system.Metrics.Riding == 0,
                "Boarding riders must be released immediately.");
            system = Reload(world, system);
            Pass(system.SetCarOutOfService(1, 1, false));
            Advance(system, 235);
            Pass(system.SetBankOutOfService(1, true));
            Check(system.Metrics.Riding == 1 && system.Cars.Single().TargetFloor == 5,
                "A rider left in the middle of a segment.");
            system = Reload(world, system);
            Advance(system, 305);
            Check(system.JourneyFor(1) is { Floor: 5, State: JourneyState.Unreachable } && system.Metrics.Riding == 0,
                "Outage must leave a stranded rider at the next actual landing.");
            Pass(system.SetBankOutOfService(1, false));
            Advance(system, 590);
            Check(system.JourneyFor(1)?.State == JourneyState.Arrived, "The released rider never replanned.");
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
