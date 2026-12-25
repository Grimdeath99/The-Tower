using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class StopScheduleCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        const int x = 4;
        const int lunch = 11 * 3600;
        var express = HighCapacityLift.ExpressLarge;
        ConstructionWorld Tower(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top + 1; floor++) Pass(world.BuildFloor(floor));
            return world;
        }

        cases.Add(("Timed stops: incoming tick updates routes without charging for unused stops", () =>
        {
            const int day = 997;
            var world = Tower(15);
            var t = new TransportSystem(world, ticksPerDay: day);
            Pass(t.InstallBank(express.Definition(1, x, 0, 15, 1, [])));
            var plan = new StopSchedule([0, 5], [0, 5, 10], [0, 15], [0, 10]);
            Apply(t, 1, plan);
            int direct = 10 * express.TravelTicksPerFloor + 2 * express.DoorTicks + t.Ruleset.ExpectedElevatorWaitTicks;
            foreach (var (hour, expected, seconds) in new (int, int[], int?)[]
                { (0, plan.Night, direct), (6, plan.Morning, null), (11, plan.Lunch, direct),
                  (15, plan.Evening, null), (21, plan.Night, direct), (24, plan.Night, direct), (30, plan.Morning, null) })
            {
                int boundary = (hour * day + 23) / 24;
                var prior = t.Cars.Single().Stops;
                Advance(t, boundary - 1);
                Check(t.Cars.Single().Stops.SequenceEqual(prior), $"Service changed before hour {hour}.");
                Advance(t, boundary);
                var car = t.Cars.Single();
                Check(!car.Changing && car.Stops.SequenceEqual(expected) && car.RunningStops.SequenceEqual(expected) &&
                    t.PublicTripSeconds(0, x, 10, x) == seconds && t.CanTravelStepFree(0, x, 10, x) == seconds.HasValue &&
                    t.CanAccessAny(0, x, x, [10], TransportActivity.Public) == seconds.HasValue,
                    $"Stale route, access or trip estimate at hour {hour}.");
            }
        }));

        cases.Add(("Timed stops: validate all tabs, fixed and timed standby, copies and all-day clients", () =>
        {
            var world = Tower(20);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(express.Definition(1, x, 0, 20, 1, [])));
            var plan = new StopSchedule([5, 10], [0, 10, 20], [0, 5, 6, 20], [0, 5]);
            var standby = new StandbySchedule(10, 20, 5, null);
            long balance = world.CashMinor;
            var before = Save(t);
            foreach (var (period, invalid) in new[]
            {
                ("Morning", plan with { Morning = [5] }),
                ("Lunch", plan with { Lunch = [0, 10, 10] }),
                ("Evening", plan with { Evening = [-1, 5, 15] }),
                ("Morning", plan with { Morning = [5, 21] })
            })
            {
                var preview = t.PreviewCarConfiguration(1, 1, plan.Night, null, null, invalid);
                Check(!preview.Success && preview.Message.Contains(period, StringComparison.OrdinalIgnoreCase) &&
                    !t.ConfigureCar(1, 1, plan.Night, null, null, invalid).Success, $"Invalid {period} accepted or not identified.");
            }
            Check(!t.ConfigureCar(1, 1, plan.Night, 0, null, plan).Success &&
                !t.ConfigureCar(1, 1, plan.Night, null, standby with { Lunch = 5 }, plan).Success &&
                !t.ConfigureCar(1, 1, plan.Morning, null, standby, plan).Success && Save(t) == before,
                "Invalid standby or active tab was accepted or changed the tower.");
            Pass(t.ConfigureCar(1, 1, plan.Night, null, standby, plan));
            plan.Morning[0] = 999;
            var report = t.Cars.Single();
            report.StopSchedule!.Lunch[0] = 999;
            report.Stops[0] = report.RunningStops[0] = 999;
            var car = t.Cars.Single();
            Check(car.StopSchedule!.Morning.SequenceEqual([5, 10]) && car.StopSchedule!.Lunch.SequenceEqual([0, 10, 20])
                && car.Stops.SequenceEqual([0, 5]) && car.RunningStops.SequenceEqual([0, 5])
                && world.CashMinor == balance && car.Capacity == 32, "An edit changed equipment, cost or shared a mutable route.");
            Pass(t.ConfigureCar(1, 1, car.Stops, null));
            Check(t.Cars.Single() is { StandbySchedule: null, StopSchedule: not null },
                "An old standby client discarded the passenger timetable.");
            Pass(t.ConfigureCar(1, 1, car.Stops, null, standby));
            Pass(t.AddManagedCar(1, 1));
            t = Reload(world, t);
            var copy = t.Cars[1];
            Check(copy is { StandbyFloor: null, StandbySchedule: null, StopSchedule: not null } &&
                Enum.GetValues<StandbyPeriod>().All(p => copy.StopSchedule!.For(p).SequenceEqual(car.StopSchedule!.For(p))),
                "Added car lost a route or copied standby.");
            Pass(t.ConfigureCar(1, 1, [0, 20], null, allDayStops: true));
            Check(t.Cars[0].StopSchedule == null && t.Cars[0].Stops.SequenceEqual([0, 20]) &&
                t.Cars[1].StopSchedule!.Lunch.SequenceEqual([0, 10, 20]), "All-day edit leaked to the copied car.");
        }));

        cases.Add(("Timed stops: a hidden tab cannot open a landing in a three-storey lobby void", () =>
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            Pass(world.BuildLobby(0, 7, 17, 3));
            Pass(world.BuildFloorSpan(3, 7, 17));
            var t = new TransportSystem(world);
            Pass(t.InstallBank(HighCapacityLift.Large.Definition(1, 10, 0, 3, 1, []) with
                { Stops = [0, 3], Landings = [0, 3] }));
            var invalid = new StopSchedule([0, 3], [0, 1, 3], [0, 3], [0, 3]);
            var before = Save(t);
            var result = t.ConfigureCar(1, 1, [0, 3], null, stopSchedule: invalid);
            Check(!result.Success && result.Message.Contains("Lunch", StringComparison.OrdinalIgnoreCase) && Save(t) == before,
                "The lobby's open space was treated as a supported door.");
        }));

        cases.Add(("Timed stops: closing doors retain accepted riders and both requested destinations", () =>
        {
            var world = Tower(15);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(express.Definition(1, x, 0, 15, 1, [5, 10])));
            Pass(t.RequestJourney(1, 0, x, 5, x));
            Pass(t.RequestJourney(2, 0, x, 10, x));
            Advance(t, 5);
            Check(!t.ConfigureCar(1, 1, [0, 10], null, allDayStops: true).Success,
                "A fixed route was edited with riders aboard.");
            var later = new StopSchedule([0, 15], [5, 15], [5, 10], [0, 5, 10, 15]);
            Apply(t, 1, later);
            Check(t.Cars.Single() is { Changing: false, State: CarState.Closing, RemainingTicks: 2, PassengerCount: 2 },
                "A future-only edit disturbed the closing doors.");
            Apply(t, 1, later with { Night = [10, 15] });
            var car = t.Cars.Single();
            Check(car is { Changing: true, State: CarState.Closing, Floor: 0, RemainingTicks: 2, PassengerCount: 2 }
                && car.Stops.SequenceEqual([10, 15]) && car.RunningStops.SequenceEqual([0, 5, 10, 15]) &&
                !t.CanReach(0, x, 5, x) && !t.CanReach(10, x, 15, x),
                "A draining car changed its route or remained publicly available.");
            Pass(t.RequestJourney(3, 10, x, 15, x));
            t = Reload(world, t);
            // Dispatch on tick 7, travel ten ticks, then open and unload at F5.
            Advance(t, 20);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived && t.JourneyFor(2)?.State == JourneyState.Riding &&
                t.JourneyFor(3)?.State == JourneyState.Unreachable &&
                t.Cars.Single() is { Changing: true, Floor: 5, State: CarState.Boarding, RemainingTicks: 1 },
                "The first passenger missed their requested landing or its door cycle.");
            Advance(t, 28);
            Check(t.Cars.Single() is { State: CarState.Traveling, TargetFloor: 10, RemainingTicks: 5 },
                "The second passenger did not continue to their stop.");
            var restored = Reload(world, t);
            foreach (var run in new[] { t, restored })
            {
                Advance(run, 35);
                Check(run.JourneyFor(2)?.State == JourneyState.Riding, "Passenger left before the original arrival.");
                Advance(run, 36);
                Check(run.JourneyFor(2)?.State == JourneyState.Arrived && run.Cars.Single().Changing,
                    "The second passenger missed their stop or the route switched before the doors closed.");
                Advance(run, 39);
                Check(!run.Cars.Single().Changing && run.CanReach(10, x, 15, x),
                    "New route failed to open at the final landing.");
                Advance(run, 60);
                Check(run.JourneyFor(3)?.State == JourneyState.Arrived, "The retained request was never retried.");
            }
            Check(Save(t) == Save(restored), "Reload changed a ride in progress.");
        }));

        cases.Add(("Timed stops: two switches during a long journey use the latest route", () =>
        {
            // Morning, Lunch and Evening start on ticks 14, 25 and 34 during the same ride.
            const int day = 54;
            var world = Tower(15);
            var t = new TransportSystem(world, ticksPerDay: day);
            Pass(t.InstallBank(express.Definition(1, x, 0, 15, 1, [])));
            var plan = new StopSchedule([0, 5], [0, 10], [5, 15], [0, 15]);
            Apply(t, 1, plan);
            Pass(t.RequestJourney(1, 0, x, 15, x));
            Advance(t, 26);
            var car = t.Cars.Single();
            Check(car is { Changing: true, TargetFloor: 15, RemainingTicks: 11 } &&
                car.Stops.SequenceEqual(plan.Lunch) && car.RunningStops.SequenceEqual(plan.Night),
                "A second switch changed the occupied segment or left a stale plan.");
            t = Reload(world, t, day: day);
            Advance(t, 43);
            Check(t.Cars.Single() is { Changing: false, Floor: 15 } && t.CanReach(15, x, 5, x) &&
                !t.CanReach(15, x, 0, x) && t.JourneyFor(1)?.State == JourneyState.Arrived,
                "The car activated a superseded period after alighting.");
        }));

        cases.Add(("Timed stops: finish an empty segment then choose the lower of two equidistant landings", () =>
        {
            const int origin = lunch - 5;
            var world = Tower(10);
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(express.Definition(1, x, 0, 10, 1, [5])));
            var plan = new StopSchedule([0, 5, 10], [0, 10], [0, 5], [0, 10]);
            Pass(t.ConfigureCar(1, 1, plan.Morning, null, new(10, null, null, null), plan));
            Advance(t, 4);
            var restored = Reload(world, t, origin);
            foreach (var run in new[] { t, restored })
            {
                Advance(run, 5);
                Check(run.Cars.Single() is { State: CarState.Traveling, Changing: true, Floor: 0,
                        TargetFloor: 5, RemainingTicks: 5, StandbyFloor: null } && !run.CanReach(0, x, 10, x),
                    "The switch redirected a moving car or offered its empty segment.");
                Advance(run, 15);
                Check(run.Cars.Single() is { State: CarState.Traveling, Changing: true, Floor: 5,
                        TargetFloor: 0, RemainingTicks: 5, PassengerCount: 0 } && !run.CanReach(0, x, 10, x),
                    "The car teleported, waited at empty doors or chose the upper stop.");
            }
            restored = Reload(world, restored, origin);
            Advance(t, 20);
            Advance(restored, 20);
            Check(t.Cars.Single() is { State: CarState.Idle, Floor: 0, Changing: false } &&
                t.CanReach(0, x, 10, x) && Save(t) == Save(restored), "Empty handoff did not complete on arrival.");
        }));

        cases.Add(("Timed stops: outage and suspension during a move between disjoint zones", () =>
        {
            const int origin = lunch - 1;
            foreach (bool outage in new[] { true, false })
            {
                var world = Tower(15);
                var t = new TransportSystem(world, clockOriginSeconds: origin);
                Pass(t.InstallBank(express.Definition(1, x, 0, 15, 1, [5, 10])));
                var plan = new StopSchedule([0, 5], [10, 15], [5, 10], [0, 5]);
                Apply(t, 1, plan);
                Advance(t, 4);
                var moving = t.Cars.Single();
                Check(moving is { State: CarState.Traveling, Changing: true, Floor: 0, TargetFloor: 10 }
                    && !t.CanReach(10, x, 15, x), "The new zone opened before the car arrived.");
                if (outage) t.ApplyPower(t.Drives().ToHashSet());
                else Pass(t.SetCarOutOfService(1, 1, true));
                Check(t.Cars.Single().DrawFloor == moving.DrawFloor, "The outage moved the car instantly.");
                t = Reload(world, t, origin);
                Advance(t, 22);
                Check(t.Cars.Single() is { State: CarState.OutOfService, Floor: 10, StopSchedule: not null } &&
                    !t.CanReach(10, x, 15, x), "An unavailable car moved beyond its first safe landing or offered service.");
                Pass(t.RequestJourney(1, 10, x, 15, x));
                if (outage) t.ApplyPower(new HashSet<TransportSystem.Drive>());
                else Pass(t.SetCarOutOfService(1, 1, false));
                Advance(t, 52);
                Check(t.JourneyFor(1)?.State == JourneyState.Arrived && t.Cars.Single().Stops.SequenceEqual(plan.Lunch),
                    "Service resumed in the old zone or failed to retry the waiting person.");
            }
        }));

        cases.Add(("Timed stops: a previously unreachable passenger retries a new transfer", () =>
        {
            var world = Tower(15);
            var t = new TransportSystem(world, clockOriginSeconds: lunch - 2);
            Pass(t.InstallBank(express.Definition(1, x, 0, 15, 1, [], carsPerShaft: 2)));
            Pass(t.ConfigureCar(1, 1, [0, 5], null));
            Apply(t, t.Cars[1].CarId, new([0, 10], [5, 15], [0, 15], [0, 15]));
            Pass(t.RequestJourney(1, 0, x, 15, x));
            Advance(t, 5);
            Check(t.JourneyFor(1) is { State: JourneyState.Unreachable, DestinationFloor: 15 },
                "Passenger boarded a car while it was still moving to the new route.");
            Advance(t, 18);
            Check(t.JourneyFor(1) is { State: JourneyState.Riding, CarId: 1, NextStopFloor: 5 } &&
                t.DiagnoseRoute(0, x, 15, x).Route.Count(leg => leg.Kind == RouteKind.Elevator) == 2,
                "Availability after repositioning did not invalidate the failed transfer path.");
            Advance(t, 80);
            Check(t.JourneyFor(1) is { State: JourneyState.Arrived, TransferCount: 1, Floor: 15 },
                "The saved goal did not survive the transfer.");
        }));

        foreach (string type in new[] { "local", "express", "deluxe", "service" })
        {
            cases.Add(($"Timed stops: legacy {type} retains occupied segment timing and access", () =>
            {
                const int origin = lunch - 10;
                var world = Tower(3);
                bool duty = type == "service";
                var d = new BankDefinition(1, x, 0, 3, [0, 1, 3], 4, 7, 2, duty, TypeId: type);
                var baseline = new TransportSystem(world, clockOriginSeconds: origin);
                var t = new TransportSystem(world, clockOriginSeconds: origin);
                Pass(baseline.InstallBank(d));
                Pass(t.InstallBank(d));
                Check(!Save(t).Contains("StopSchedule"), "An all-day legacy save gained a timetable.");
                t = Reload(world, t, origin);
                Apply(t, 1, new([0, 1, 3], [1, 2], [0, 3], [0, 3]));
                Pass(t.RequestJourney(1, 0, x, 3, x, service: duty));
                Pass(baseline.RequestJourney(1, 0, x, 3, x, service: duty));
                for (int tick = 1; tick <= 40; tick++)
                {
                    if (tick == 13) t = Reload(world, t, origin);
                    Advance(t, tick);
                    Advance(baseline, tick);
                    Check(t.JourneyFor(1)!.State == baseline.JourneyFor(1)!.State, "Changed passenger timing.");
                    if (baseline.JourneyFor(1)!.State == JourneyState.Arrived) break;
                    var actual = t.Cars.Single();
                    var expected = baseline.Cars.Single();
                    Check(actual.State == expected.State && actual.RemainingTicks == expected.RemainingTicks &&
                        actual.DrawFloor == expected.DrawFloor && actual.TargetFloor == expected.TargetFloor &&
                        (tick < 10 || actual.Changing), "The legacy clock, direction or doors changed during a ride.");
                }
                Advance(t, 55);
                Check(t.JourneyFor(1)?.State == JourneyState.Arrived && t.Cars.Single() is { Floor: 2, Changing: false }
                    && t.CanReach(1, x, 2, x, service: duty) && !t.CanReach(0, x, 3, x, service: duty)
                    && (!duty || !t.CanReach(1, x, 2, x)), "The legacy route or its access policy was lost.");
            }));
        }

        cases.Add(("Timed stops: a legacy car closing empty at a shared stop survives an edit and save", () =>
        {
            var world = Tower(4);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(new(1, x, 0, 4, [0, 2, 4], 4, 5, 4)));
            Pass(t.RequestJourney(1, 0, x, 2, x));
            while (t.CurrentTick < 80 && t.Cars.Single() is not { Floor: 2, State: CarState.Closing, PassengerCount: 0 })
                t.Step(t.CurrentTick + 1);
            Check(t.Cars.Single() is { Floor: 2, State: CarState.Closing, PassengerCount: 0 },
                "The legacy car never reached the final door close.");
            Apply(t, 1, new([0, 2], [0, 4], [2, 4], [0, 2]));
            var restored = Reload(world, t);
            Check(Save(t) == Save(restored), "Reload changed the car at its shared stop.");
            Advance(t, 90);
            Advance(restored, 90);
            Check(Save(t) == Save(restored) && restored.Cars.Single() is { Floor: 2, Changing: false } &&
                restored.CanReach(2, x, 0, x) && !restored.CanReach(2, x, 4, x),
                "A closing legacy car failed to activate the scheduled service.");
        }));

        cases.Add(("Timed stops: replacement bank across the same hall preserves the original queue age", () =>
        {
            const int replacement = 12;
            var world = Tower(10);
            var t = new TransportSystem(world, clockOriginSeconds: lunch - 20);
            Pass(t.InstallBank(express.Definition(1, x, 0, 10, 1, [5])));
            Pass(t.InstallBank(express.Definition(2, replacement, 0, 5, 1, [])));
            Apply(t, 1, new([0, 5], [0, 10], [0, 10], [0, 5]));
            Advance(t, 7);
            for (int id = 1; id <= 33; id++) Pass(t.RequestJourney(id, 0, x, 5, x));
            // Fill the second car too, so dispatch cannot divert the overflow before Lunch.
            for (int id = 34; id <= 65; id++) Pass(t.RequestJourney(id, 0, replacement, 5, replacement));
            Advance(t, 19);
            Check(t.JourneyFor(33) is { State: JourneyState.Waiting, BankId: 1, WaitSinceTick: 7 },
                "Expected one overflow call at the first bank.");
            Advance(t, 23);
            Check(t.JourneyFor(33) is { State: JourneyState.Walking, X: > x and < replacement },
                "The reassigned passenger should walk to the other shaft.");
            t = Reload(world, t, origin: lunch - 20);
            Advance(t, 40);
            Check(t.JourneyFor(33) is { State: JourneyState.Waiting, BankId: 2, X: replacement,
                WaitSinceTick: 7, NextStopFloor: 5 }, "A transfer to another bank reset the original hall request.");
            Advance(t, 70);
            Check(t.JourneyFor(33) is { State: JourneyState.Arrived, Floor: 5, TotalWaitTicks: 37 },
                $"The passenger's wait changed when switching banks. {t.JourneyFor(33)}");
        }));

        cases.Add(("Timed stops: eight-car rush preserves queue ages and matches four-worker dispatch", () =>
        {
            const int origin = lunch - 20;
            var world = Tower(10);
            var serial = new TransportSystem(world, clockOriginSeconds: origin);
            for (int id = 1; id <= 2; id++)
            {
                Pass(serial.InstallBank(express.Definition(id, 24 * id, 0, 10, 1, [], carsPerShaft: 8)));
                foreach (var car in serial.Cars.Where(c => c.BankId == id))
                {
                    int[] next = car.Slot % 2 == 1 ? [0, 5] : [0, 10];
                    Apply(serial, car.CarId, new([0, 10], next, [5, 10], [0, 10]), id);
                }
            }
            Advance(serial, 7);
            for (int id = 1; id <= 2; id++)
                for (int i = 1; i <= 264; i++)
                    Pass(serial.RequestJourney(id * 1000 + i, 0, 24 * id, 10, 24 * id));
            var parallel = Reload(world, serial, origin);
            using var pool = new TowerWorkerPool(4);
            void CompareAt(int tick)
            {
                Advance(serial, tick);
                pool.TryCoordinate(() => Advance(parallel, tick))!.GetAwaiter().GetResult();
                Check(Save(serial) == Save(parallel), $"Serial and parallel stop changes diverged at {tick}.");
            }

            CompareAt(19);
            var original = serial.ManagedCars;
            Check(original.Count == 16 && original.All(c => c.PassengerCount == 32 && c.AssignedCount == 1),
                "Rush fixture needs sixteen full cars with a queued call each.");
            var queues = serial.Journeys.Where(j => j.State == JourneyState.Waiting).ToArray();
            CompareAt(20);
            var switched = serial.ManagedCars;
            foreach (var car in switched)
            {
                var old = original.Single(c => c.BankId == car.BankId && c.CarId == car.CarId);
                bool changes = car.Slot % 2 == 1;
                Check(car.Changing == changes && car.RemainingTicks == old.RemainingTicks - 1 &&
                    car.PassengerIds.SequenceEqual(old.PassengerIds) && (!changes || car.AssignedCount == 0),
                    "A period boundary lost riders, reset a travel timer or retained a draining car’s queue.");
            }
            foreach (var queued in queues)
            {
                var waiting = serial.JourneyFor(queued.PersonId)!;
                Check(waiting is { State: JourneyState.Waiting, WaitSinceTick: 7, NextStopFloor: 10 }
                    && switched.Any(c => c.BankId == waiting.BankId && c.CarId == waiting.CarId && !c.Changing),
                    "Reassignment changed the original queue time or chose an unavailable car.");
            }
            CompareAt(37);
            CompareAt(64);
            CompareAt(140);
            Check(serial.Journeys.All(j => j.State == JourneyState.Arrived) &&
                serial.Metrics is { WaitSampleCount: 528, AbandonedTrips: 0 },
                "The rush left a passenger behind or counted a rider twice.");
        }));
    }

    private static void Apply(TransportSystem t, int car, StopSchedule plan, int bank = 1) =>
        Pass(t.ConfigureCar(bank, car, plan.For(t.ActiveStandbyPeriod), null, stopSchedule: plan));

    private static void Advance(TransportSystem t, int tick)
    {
        while (t.CurrentTick < tick) t.Step(t.CurrentTick + 1);
    }

    private static string Save(TransportSystem t) => JsonSerializer.Serialize(t.CaptureSnapshot());

    private static TransportSystem Reload(ConstructionWorld world, TransportSystem t, int origin = 0, int day = 86_400) =>
        TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!,
            ruleset: null, clockOriginSeconds: origin, ticksPerDay: day);

    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
