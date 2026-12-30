using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class EightCarTrafficCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        ConstructionWorld Tower(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top + 1; floor++) Pass(world.BuildFloor(floor));
            return world;
        }

        cases.Add(("Shared express shaft: first 256 ride once, overflow waits and three saved phases resume", () =>
        {
            const int riders = 256, overflow = 19;
            var world = Tower(25);
            var system = new TransportSystem(world);
            var model = HighCapacityLift.ExpressLarge;
            int x = world.SiteWidth - model.Width;
            Pass(system.InstallBank(model.Definition(1, x, 0, 25, 1, [], carsPerShaft: 8)));
            Check(system.Cars.Count == 8 && system.Cars.All(c => c.ShaftId == 1 && c.X == x) &&
                system.Cars.Select(c => c.Slot).SequenceEqual(Enumerable.Range(1, 8)) &&
                system.Cars.Select(c => c.CarId).SequenceEqual([1, 5, 9, 13, 17, 21, 25, 29]),
                "Expected eight stable car slots at the last available shaft.");
            foreach (var car in system.Cars) Pass(system.ConfigureCar(1, car.CarId, car.Stops, 0));
            var boardings = new List<long>();
            system.TrafficObserved += (kind, id, _, _) => { if (kind == TrafficEvent.Boarded) boardings.Add(id); };
            for (int id = 1; id <= riders + overflow; id++) Pass(system.RequestJourney(id, 0, x, 25, x));
            Advance(system, 5);
            Check(system.Cars.All(c => c is { State: CarState.Closing, PassengerCount: 32, RemainingTicks: 2 }) &&
                boardings.Order().SequenceEqual(Enumerable.Range(1, riders).Select(i => (long)i)) &&
                system.Cars.SelectMany(c => c.PassengerIds).Order().SequenceEqual(boardings.Order()),
                "The first group did not occupy exactly 256 distinct express seats.");
            Check(system.ManagedCars.Sum(c => c.AssignedCount) == overflow &&
                system.Journeys.Count(j => j.State == JourneyState.Waiting && j.CarId.HasValue && j.PersonId > riders) == overflow,
                "Overflow passengers lost their assignments or displaced earlier requests.");

            var restored = Load(world, system);
            void CompareAt(int tick)
            {
                Advance(system, tick);
                Advance(restored, tick);
                Check(Save(system) == Save(restored), $"Shared-shaft snapshot diverged at tick {tick}.");
            }

            CompareAt(32);
            Check(system.Cars.All(c => c.State == CarState.Traveling && c.DrawFloor == 12.5 &&
                c.PassengerCount == 32), "Cars sharing one position blocked or displaced one another.");
            restored = Load(world, restored);
            CompareAt(116);
            Check(boardings.Count == riders && system.Metrics.Waiting == overflow &&
                system.Journeys.Count(j => j.State == JourneyState.Arrived) == riders,
                "Overflow boarded before a car returned, or abandoned the hall.");
            CompareAt(117);
            Check(system.Metrics.Riding == overflow && system.Metrics.Waiting == 0 &&
                boardings.Order().SequenceEqual(Enumerable.Range(1, riders + overflow).Select(i => (long)i)),
                "The second departure duplicated or missed passengers.");
            CompareAt(200);
            Check(system.Journeys.All(j => j.State == JourneyState.Arrived && j.Floor == 25 && j.TransferCount == 0) &&
                system.Cars.All(c => c is { Returning: true, PassengerCount: 0, TargetFloor: 0, RemainingTicks: 25 }),
                "An express rider or empty return was lost.");
            restored = Load(world, restored);
            CompareAt(225);
            Check(system.Cars.All(c => c is { State: CarState.Idle, Returning: false, Floor: 0 }) &&
                system.Metrics.AbandonedTrips == 0 && system.Metrics.WaitSampleCount == riders + overflow,
                "The shared shaft did not settle with all eight cars ready.");
        }));

        cases.Add(("Shared local shaft: 500 outbound and 180 return riders clear a three-floor shuttle within 68 ticks", () =>
        {
            const int x = 6, top = 3;
            var world = Tower(top);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, x, 0, top, 1, [], carsPerShaft: 8)));
            for (int id = 1; id <= 500; id++) Pass(t.RequestJourney(id, 0, x, top, x));
            for (int tick = 1; tick <= 68; tick++)
            {
                if (tick == 8)
                    for (int id = 501; id <= 680; id++) Pass(t.RequestJourney(id, top, x, 0, x));
                if (tick == 14) t.ApplyPower(t.Drives().Take(2).ToHashSet());
                if (tick == 17) t.ApplyPower(new HashSet<TransportSystem.Drive>());
                t.Step(tick);
                var cars = t.Cars;
                var journeys = t.Journeys;
                var passengers = cars.SelectMany(c => c.PassengerIds).Order().ToArray();
                Check(cars.Count(c => c.PowerLost) == (tick is >= 14 and < 17 ? 2 : 0) &&
                    cars.All(c => c.PassengerCount <= 24) && journeys.Count == (tick < 8 ? 500 : 680) &&
                    passengers.SequenceEqual(journeys.Where(j => j.State == JourneyState.Riding).Select(j => j.PersonId).Order()) &&
                    journeys.All(j => j.State is JourneyState.Waiting or JourneyState.Riding or JourneyState.Arrived),
                    $"A passenger or car had an invalid state on tick {tick}.");
                if (tick == 7) Check(passengers.SequenceEqual(Enumerable.Range(1, 192).Select(id => (long)id)),
                    "The first departure did not carry the oldest 192 passengers.");
                if (tick == 15) t = Load(world, t);
            }
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived && j.Floor == j.DestinationFloor),
                $"After 68 ticks {t.Metrics.Waiting} people were waiting and {t.Metrics.Riding} were riding.");
        }));

        cases.Add(("Shared local shaft: 192 riders use eight independent routes and standby floors", () =>
        {
            const int x = 6;
            var world = Tower(27);
            var system = new TransportSystem(world);
            Pass(system.InstallBank(HighCapacityLift.Large.Definition(1, x, 0, 27, 1, [], carsPerShaft: 8)));
            (int[] Stops, int Home, int Target)[] plans =
            [
                ([0, 1, 2, 3, 6, 12, 18, 24, 27], 0, 1),
                ([0, 3, 4, 5, 6, 12, 18, 24, 27], 3, 4),
                ([0, 6, 7, 8, 9, 12, 18, 24, 27], 6, 7),
                ([0, 6, 9, 10, 11, 12, 18, 24, 27], 9, 10),
                ([0, 6, 12, 13, 14, 15, 18, 24, 27], 12, 13),
                ([0, 6, 12, 15, 16, 17, 18, 19, 20, 21, 24, 27], 18, 16),
                ([0, 6, 12, 18, 21, 22, 23, 24, 27], 21, 22),
                ([0, 6, 12, 18, 24, 25, 26, 27], 24, 25)
            ];
            foreach (var car in system.Cars)
            {
                var plan = plans[car.Slot - 1];
                Pass(system.ConfigureCar(1, car.CarId, plan.Stops, plan.Home));
            }
            for (int id = 1; id <= 192; id++)
                Pass(system.RequestJourney(id, 0, x, plans[(id - 1) % 8].Target, x));
            Advance(system, 5);
            Check(system.Cars.All(c => c.PassengerCount == 24 &&
                c.PassengerIds.All(id => (id - 1) % 8 + 1 == c.Slot)), "A rider entered a bypassing car.");
            Advance(system, 20);
            Check(system.Cars.Any(c => c.Floor == 0 && c.State == CarState.Idle) &&
                system.Cars.Any(c => c.PassengerCount > 0 && c.State == CarState.Traveling),
                "Cars in the shaft moved in lockstep.");
            system = Load(world, system);
            Advance(system, 100);
            Check(system.Cars.All(c => c.State == CarState.Idle && c.Floor == plans[c.Slot - 1].Home) &&
                system.Journeys.All(j => j.State == JourneyState.Arrived && j.Floor == j.DestinationFloor),
                "An individual local service pattern or standby destination was lost on reload.");
        }));

        cases.Add(("Shared shafts: adjacent eight-car shafts and per-car power match four-worker dispatch", () =>
        {
            var world = Tower(5);
            var serial = new TransportSystem(world);
            var model = HighCapacityLift.ExpressLarge;
            // Two banks trigger parallel scoring. Installing the second one
            // also invalidates the first bank’s hall calls for parallel replanning.
            for (int bank = 1; bank <= 2; bank++)
            {
                int x = bank * 24;
                int shafts = bank == 1 ? 2 : 1;
                Pass(serial.InstallBank(model.Definition(bank, x, 0, 5, shafts, [], carsPerShaft: 8)));
                foreach (var car in serial.Cars.Where(c => c.BankId == bank))
                    Pass(serial.ConfigureCar(bank, car.CarId, car.Stops, 0));
                for (int id = 1; id <= shafts * 256; id++)
                    Pass(serial.RequestJourney(bank * 1000 + id, 0, x, 5, x));
            }
            var parallel = Load(world, serial);
            static void Run(TransportSystem run)
            {
                Advance(run, 8);
                var groups = run.Cars.GroupBy(c => (c.BankId, c.ShaftId)).ToArray();
                Check(groups.Length == 3 && groups.All(g => g.Select(c => c.X).Distinct().Count() == 1 &&
                    g.Select(c => c.Slot).Distinct().Count() == 8 && g.Sum(c => c.PassengerCount) == 256) &&
                    run.Cars.SelectMany(c => c.PassengerIds).Distinct().Count() == 768,
                    "Adjacent shafts failed to fill independently.");
                Advance(run, 28);
                Check(run.Cars.All(c => c.Returning), "Expected all cars to be returning empty.");
                var selected = run.Cars.Single(c => c.BankId == 1 && c.ShaftId == 2 && c.Slot == 4);
                var drive = run.Drives().Single(d => d.Bank == selected.BankId && d.Car == selected.CarId);
                run.ApplyPower(new HashSet<TransportSystem.Drive> { drive });
                Advance(run, 50);
                Check(run.Cars.Count(c => c.PowerLost) == 1 &&
                    run.Cars.Single(c => c.PowerLost) is { ShaftId: 2, Slot: 4, Floor: 0, State: CarState.OutOfService } &&
                    run.Cars.Count(c => c.State == CarState.Idle) == 23 &&
                    run.Journeys.All(j => j.State == JourneyState.Arrived), "Outage affected another car or lost a ride.");
            }
            Run(serial);
            using var pool = new TowerWorkerPool(4);
            pool.TryCoordinate(() => Run(parallel))!.GetAwaiter().GetResult();
            Check(Save(serial) == Save(parallel), "Shared car assignment or final state differs across worker counts.");
        }));
    }

    private static void Advance(TransportSystem system, int tick)
    {
        while (system.CurrentTick < tick) system.Step(system.CurrentTick + 1);
    }
    private static string Save(TransportSystem system) => JsonSerializer.Serialize(system.CaptureSnapshot());
    private static TransportSystem Load(ConstructionWorld world, TransportSystem system) =>
        TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(system))!);
    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
