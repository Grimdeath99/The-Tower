using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class StandbyScheduleCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        const int x = 4;
        ConstructionWorld Tower(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top + 1; floor++) Pass(world.BuildFloor(floor));
            return world;
        }

        cases.Add(("Standby clock: each switch, midnight and the next morning on whole and uneven days", () =>
        {
            var world = Tower(0);
            foreach (int day in new[] { 86_400, 997, 1_441 })
            {
                var t = new TransportSystem(world, ticksPerDay: day);
                foreach (int hour in new[] { 0, 6, 11, 15, 21, 24, 30 })
                {
                    int boundary = (hour * day + 23) / 24;
                    foreach (int tick in new[] { Math.Max(0, boundary - 1), boundary })
                    {
                        Advance(t, tick);
                        int minute = (int)((long)tick * 1440 / day % 1440);
                        var expected = (minute / 60) switch
                        {
                            >= 6 and < 11 => StandbyPeriod.Morning,
                            >= 11 and < 15 => StandbyPeriod.Lunch,
                            >= 15 and < 21 => StandbyPeriod.Evening,
                            _ => StandbyPeriod.Night
                        };
                        Check(t.ActiveStandbyPeriod == expected && t.StandbyTime == $"{minute / 60:00}:{minute % 60:00}",
                            $"Clock mismatch at tick {tick} of {day}: {t.StandbyTime}, {t.ActiveStandbyPeriod}.");
                    }
                }
            }
        }));

        cases.Add(("Standby: legacy fixed saves, incoming-tick motion, Hold at night and return to all day", () =>
        {
            const int day = 240;
            var world = Tower(3);
            var t = new TransportSystem(world, ticksPerDay: day);
            int[] stops = [0, 1, 2, 3];
            Pass(t.InstallBank(new(1, x, 0, 3, stops, TravelTicksPerFloor: 1)));
            Pass(t.ConfigureCar(1, 1, stops, 0));
            Check(!Save(t).Contains("StandbySchedule"), "A fixed car wrote a time schedule.");
            t = Reload(world, t, day: day);
            Check(t.Cars.Single() is { StandbyFloor: 0, StandbySchedule: null }, "Legacy fixed standby was lost.");
            var schedule = new StandbySchedule(1, 2, 3, null);
            Pass(t.ConfigureCar(1, 1, stops, null, schedule));
            foreach (var (tick, floor, home) in new (int, int, int?)[]
                { (59, 0, null), (60, 1, 1), (110, 2, 2), (150, 3, 3), (210, 3, null), (240, 3, null), (301, 1, 1) })
            {
                Advance(t, tick);
                var car = t.Cars.Single();
                Check(car.Floor == floor && car.StandbyFloor == home && car.State == CarState.Idle &&
                    schedule.For(t.ActiveStandbyPeriod) == home, $"Legacy standby mismatch on tick {tick}.");
            }
            Pass(t.ConfigureCar(1, 1, stops, 2));
            Advance(t, 400);
            Check(t.Cars.Single() is { StandbySchedule: null, StandbyFloor: 2, Floor: 2 },
                "Fixed standby continued switching after a legacy configuration request.");
        }));

        cases.Add(("Standby: full express, overflow, future-only edit and two switches during a ride", () =>
        {
            // Morning and Lunch fall on ticks 8 and 15, both during the first ride.
            const int day = 32;
            var world = Tower(10);
            var t = new TransportSystem(world, ticksPerDay: day);
            Pass(t.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 10, 1, [5])));
            int[] stops = [0, 5, 10];
            Pass(t.ConfigureCar(1, 1, stops, null, new(null, null, 0, 0)));
            for (int id = 1; id <= 33; id++) Pass(t.RequestJourney(id, 0, x, 5, x));
            Advance(t, 6);
            var before = Save(t);
            var riders = t.Cars.Single().PassengerIds;
            var queue = t.ManagedCars.Single().AssignedCount;
            long cash = world.CashMinor;
            int topology = t.TopologyVersion;
            var plan = new StandbySchedule(5, null, 10, 0);
            Pass(t.PreviewCarConfiguration(1, 1, stops, null, plan));
            Check(!t.ConfigureCar(1, 1, [0, 5], null, plan).Success &&
                !t.ConfigureCar(1, 1, stops, null, plan with { Evening = 3 }).Success && Save(t) == before,
                "Preview or an invalid change mutated passenger service.");
            Pass(t.ConfigureCar(1, 1, stops, null, plan));
            Check(t.Cars.Single() is { Capacity: 32, PassengerCount: 32, State: CarState.Closing, RemainingTicks: 1, StandbyFloor: 0 }
                && t.Cars.Single().PassengerIds.SequenceEqual(riders) && t.ManagedCars.Single().AssignedCount == queue
                && queue == 1 && world.CashMinor == cash && t.TopologyVersion == topology,
                "A schedule-only edit disturbed car occupancy, reservations, cost or timing.");
            Advance(t, 8);
            Check(t.Cars.Single() is { StandbyFloor: 5, State: CarState.Traveling, RemainingTicks: 9 },
                "Morning did not take effect after departure.");
            Advance(t, 15);
            Check(t.Cars.Single() is { StandbyFloor: null, PassengerCount: 32, TargetFloor: 5, RemainingTicks: 2 }
                && t.JourneyFor(33) is { State: JourneyState.Waiting, WaitSinceTick: 0, CarId: 1 },
                "Lunch Hold changed a ride or reset the remaining hall call.");
            Pass(t.ConfigureCar(1, 1, stops, null, plan with { Lunch = 10, Night = 5 }));
            Check(t.Cars.Single() is { StandbyFloor: 10, TargetFloor: 5, RemainingTicks: 2 } &&
                t.Cars.Single().PassengerIds.SequenceEqual(riders), "An in-flight edit diverted an occupied car.");
            Advance(t, 23);
            Check(t.Cars.Single() is { Floor: 5, TargetFloor: 0, StandbyFloor: 10, Returning: false },
                "The empty car ignored a waiting passenger in favor of its standby destination.");
            Advance(t, 37);
            Check(t.JourneyFor(33) is { State: JourneyState.Riding, TotalWaitTicks: 37 } && t.Metrics.WaitSampleCount == 33,
                "The overflow rider lost their original place.");
            Advance(t, 55);
            Check(t.Journeys.All(j => j.State == JourneyState.Arrived) &&
                t.Cars.Single() is { Returning: true, Floor: 5, TargetFloor: 10, StandbyFloor: 10 },
                "The empty car did not adopt the latest evening destination.");
        }));

        foreach (int? lunch in new int?[] { null, 0 })
        {
            cases.Add(($"Standby: saved return crosses lunch into {(lunch == null ? "Hold" : "a waiting pickup")}", () =>
            {
                const int origin = 11 * 3600 - 5;
                var world = Tower(15);
                var t = new TransportSystem(world, clockOriginSeconds: origin);
                Pass(t.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 15, 1, [5, 10])));
                Pass(t.ConfigureCar(1, 1, [0, 5, 10, 15], null, new(15, lunch, 10, null)));
                Advance(t, 4);
                var copy = Reload(world, t, origin);
                Check(copy.StandbyTime == "10:59" && copy.ActiveStandbyPeriod == StandbyPeriod.Morning
                    && copy.Cars.Single() is { Returning: true, StandbyFloor: 15, TargetFloor: 5, RemainingTicks: 6 }
                    && Save(copy) == Save(t), "The paused view disagrees with the restored segment.");
                foreach (var run in new[] { t, copy })
                {
                    Advance(run, 5);
                    Check(run.StandbyTime == "11:00" && run.ActiveStandbyPeriod == StandbyPeriod.Lunch &&
                        run.Cars.Single().StandbyFloor == lunch &&
                        run.Cars.Single() is { Returning: true, TargetFloor: 5, RemainingTicks: 5 },
                        "Lunch retargeted the car before the next served landing.");
                    if (lunch != null) Pass(run.RequestJourney(1, 5, x, 10, x));
                    Advance(run, 10);
                    if (lunch == null)
                    {
                        Check(run.Cars.Single() is { State: CarState.Idle, Floor: 5, Returning: false },
                            "Hold should cancel the rest of the empty return.");
                        Pass(run.RequestJourney(1, 5, x, 10, x));
                    }
                    else
                    {
                        Check(run.Cars.Single() is { State: CarState.Opening, Floor: 5, Returning: false },
                            "The waiting passenger lost priority to the new standby target.");
                        Advance(run, 14);
                        Check(run.JourneyFor(1)?.State == JourneyState.Riding, "The waiting passenger did not board.");
                    }
                    Advance(run, 55);
                    Check(run.JourneyFor(1)?.State == JourneyState.Arrived &&
                        run.Cars.Single().Floor == (lunch ?? 10), "Car did not serve its stops and then respect lunch.");
                }
                Check(Save(t) == Save(copy), "A saved return diverged across a period boundary.");
            }));
        }

        cases.Add(("Standby: suspended and unpowered cars keep tracking the clock independently", () =>
        {
            const int origin = 15 * 3600 - 2;
            var world = Tower(10);
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 10, 1, [5], carsPerShaft: 2)));
            var first = t.Cars[0];
            var second = t.Cars[1];
            Pass(t.ConfigureCar(1, first.CarId, first.Stops, null, new(null, 0, 10, null)));
            Pass(t.ConfigureCar(1, second.CarId, second.Stops, null, new(null, 0, 5, null)));
            Pass(t.SetCarOutOfService(1, second.CarId, true));
            t.ApplyPower(t.Drives().ToHashSet());
            Advance(t, 2);
            Check(t.Cars[0] is { PowerLost: true, Floor: 0, StandbyFloor: 10, Returning: false } &&
                t.Cars[1] is { Suspended: true, Floor: 0, StandbyFloor: 5, Returning: false },
                "An unavailable car moved or missed the evening switch.");
            t = Reload(world, t, origin);
            t.ApplyPower(new HashSet<TransportSystem.Drive>());
            Advance(t, 12);
            Check(t.Cars[0] is { Floor: 5, TargetFloor: 10, Returning: true } &&
                t.Cars[1] is { Floor: 0, State: CarState.OutOfService }, "Power restoration resumed a suspended car.");
            Pass(t.SetCarOutOfService(1, second.CarId, false));
            Advance(t, 22);
            Check(t.Cars[0].Floor == 10 && t.Cars[1].Floor == 5 && t.Cars.All(c => c.State == CarState.Idle),
                "Resumed cars did not honor their own active preferences.");
        }));

        cases.Add(("Standby: route-only edits retain choices and added cars inherit only the route", () =>
        {
            foreach (var bank in new BankDefinition[] { new(1, x, 0, 15, [0, 5, 10, 15]),
                HighCapacityLift.ExpressLarge.Definition(1, x, 0, 15, 1, [5, 10]) })
            {
                var world = Tower(15);
                var t = new TransportSystem(world);
                Pass(t.InstallBank(bank));
                var plan = new StandbySchedule(5, 0, 5, 15);
                Pass(t.ConfigureCar(1, 1, bank.Stops, null, plan));
                Pass(t.ConfigureCar(1, 1, [0, 5, 15]));
                Check(t.Cars[0].StandbySchedule == plan && t.Cars[0].StandbyFloor == 15 &&
                    plan.RetainStops([0, 15]) == new StandbySchedule(null, 0, null, 15),
                    "Removing an unused stop lost a choice, or the draft cleared an unrelated period.");
                Pass(t.AddManagedCar(1, 1));
                t = Reload(world, t);
                Check(t.Cars[0].StandbySchedule == plan && t.Cars[1] is { StandbyFloor: null, StandbySchedule: null }
                    && t.Cars[1].Stops.SequenceEqual([0, 5, 15]), "The added car copied standby or lost its saved route.");
                Pass(t.ConfigureCar(1, t.Cars[1].CarId, t.Cars[1].Stops, null, plan with { Night = 0 }));
                Check(t.Cars[0].StandbyFloor == 15 && t.Cars[1].StandbyFloor == 0,
                    "Changing the added car modified the first car.");
            }
        }));

        cases.Add(("Standby restore: reject an inconsistent active destination or unserved future stop", () =>
        {
            const int origin = 12 * 3600;
            var world = Tower(10);
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, x, 0, 10, 1, [5])));
            var plan = new StandbySchedule(0, 5, 10, null);
            Pass(t.ConfigureCar(1, 1, [0, 5, 10], null, plan));
            var snapshot = t.CaptureSnapshot();
            var bank = snapshot.Banks[0];
            foreach (var invalid in new[] { bank.Car with { StandbyFloor = 0 }, bank.Car with { StandbyFloor = null },
                bank.Car with { StandbySchedule = plan with { Evening = 4 } } })
            {
                snapshot.Banks[0] = bank with { Car = invalid };
                try { TransportSystem.RestoreSnapshot(world, snapshot, clockOriginSeconds: origin); }
                catch (ArgumentException) { continue; }
                throw new Exception("Invalid schedule passed restoration.");
            }
        }));

        cases.Add(("Standby: independent eight-car schedules match serial dispatch as worker counts change", () =>
        {
            const int day = 997;
            var world = Tower(15);
            var serial = new TransportSystem(world, ticksPerDay: day);
            for (int bank = 1; bank <= 2; bank++)
            {
                int bay = bank * 24;
                Pass(serial.InstallBank(HighCapacityLift.ExpressLarge.Definition(bank, bay, 0, 15, 1, [5, 10], carsPerShaft: 8)));
                foreach (var car in serial.Cars.Where(c => c.BankId == bank))
                {
                    if (bank == 2 && car.Slot == 8) Pass(serial.ConfigureCar(bank, car.CarId, car.Stops, 5));
                    else
                    {
                        int n = car.Slot - 1;
                        var plan = new StandbySchedule(n % 4 * 5, n / 2 * 5, 15 - n % 4 * 5, null);
                        Pass(serial.ConfigureCar(bank, car.CarId, car.Stops, null, plan));
                    }
                }
                for (int id = 1; id <= 64; id++) Pass(serial.RequestJourney(bank * 1000 + id, 0, bay, 5, bay));
            }
            var parallel = Reload(world, serial, day: day);
            using var pool = new TowerWorkerPool(4);
            foreach (var (workers, tick) in new[] { (4, 250), (2, 460), (1, 670), (4, 880), (2, 1000), (3, 1250) })
            {
                Advance(serial, tick);
                pool.RequestWidth(workers);
                pool.TryCoordinate(() => Advance(parallel, tick))!.GetAwaiter().GetResult();
                Check(Save(serial) == Save(parallel), $"Standby state diverged on tick {tick} with {workers} workers.");
                Check(parallel.Cars.All(c => c.StandbyFloor ==
                    (c.StandbySchedule is { } plan ? plan.For(parallel.ActiveStandbyPeriod) : 5)),
                    "Scheduled or fixed preferences did not track the live clock.");
            }
            Check(serial.Journeys.All(j => j.State == JourneyState.Arrived) &&
                serial.Cars.Where(c => c.BankId == 1).Select(c => c.StandbySchedule).Distinct().Count() == 8,
                "A passenger or an individual schedule was lost.");
        }));
    }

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
