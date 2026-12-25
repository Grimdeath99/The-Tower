using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class MultiShaftCopyCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        var local = HighCapacityLift.Large;
        var express = HighCapacityLift.ExpressLarge;
        var daytime = new ServiceSchedule(true, true, true, false);
        ConstructionWorld Tower(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top; floor++) Pass(world.BuildFloor(floor));
            return world;
        }

        cases.Add(("Multi-shaft: one publication for 24 routes, independent edits and morning restart", () =>
        {
            const int origin = 86_340, day = 1440;
            var world = Tower(24);
            var t = new TransportSystem(world, clockOriginSeconds: origin, ticksPerDay: day);
            Pass(t.InstallBank(local.Definition(1, 4, 0, 24, 2, [], carsPerShaft: 8)));
            Pass(t.InstallBank(express.Definition(2, 45, 0, 24, 3, [], carsPerShaft: 8)));
            (int, int)[] targets = [(2, 2), (1, 2), (2, 1)];
            foreach (var source in t.Cars.Where(c => c.BankId == 1 && c.ShaftId == 1))
            {
                int i = source.Slot;
                var route = new StopSchedule([0, i], [0, i + 8], [0, 24], [0, i + 16]);
                Pass(t.ConfigureCar(1, source.CarId, route.Night, null, new(i, i + 8, 24, null),
                    route, serviceSchedule: new(true, i % 2 == 0, true, true)));
            }
            Pass(t.SetCarOutOfService(2, Car(t, 2, 2, 7).CarId, true));
            var before = Save(t);
            var version = t.TopologyVersion;
            var cash = world.CashMinor;
            var drives = t.Drives().ToArray();
            string Unaffected() => JsonSerializer.Serialize(t.Cars.Where(c => !targets.Contains((c.BankId, c.ShaftId))));
            var unchanged = Unaffected();
            var preview = t.PreviewCopyShaftsSettings(1, 1, targets);
            Check(preview.Success && preview.RecipientCount == 24 && preview.Reviews.Length == 3 &&
                preview.Reviews.All(r => r.Preview.RecipientSlots.SequenceEqual(Enumerable.Range(1, 8)) &&
                    r.Preview.Coverage.Length == 4 && r.Preview.Coverage.Single(c => c.Period == StandbyPeriod.Night)
                        .Cars == (r.BankId == 2 && r.ShaftId == 2 ? 7 : 8)) && before == Save(t),
                "Preview mutated the world or counted the wrong cars.");
            Pass(t.CopyShaftsSettings(1, 1, targets));
            Check(t.TopologyVersion == version + 1 && cash == world.CashMinor && unchanged == Unaffected() &&
                t.Drives().SequenceEqual(drives) && Car(t, 2, 2, 7).Suspended,
                "The batch changed the source, other shafts, equipment, suspension or published more than once.");
            foreach (var (bank, shaft) in targets)
            for (int i = 1; i <= 8; i++)
                Check(Settings(Car(t, bank, shaft, i)) == Settings(Car(t, 1, 1, i)), "Slot received another plan.");

            version = t.TopologyVersion;
            Pass(t.CopyShaftsSettings(1, 1, targets));
            Check(t.TopologyVersion == version, "Repeating the same copy invalidated active routes.");
            Pass(t.ConfigureCar(1, 1, [0, 24], null, allDayStops: true));
            Pass(t.ConfigureCar(2, 1, [0, 17], 0));
            Car(t, 2, 2, 1).StopSchedule!.Morning[1] = 24;
            Advance(t, 1);
            t = Reload(world, t, origin, day);
            Check(t.StandbyTime == "00:00" && Car(t, 1, 2, 1).Stops.SequenceEqual([0, 17]) &&
                Car(t, 2, 2, 1).StandbySchedule?.Morning == 1 && Car(t, 2, 1, 1).StandbySchedule == null,
                "Source or sibling edits leaked through the saved settings.");
            Advance(t, 361);
            Check(t.StandbyTime == "06:00" && t.Cars.Where(c => targets.Contains((c.BankId, c.ShaftId)))
                .All(c => c.Stops.SequenceEqual([0, c.Slot]) && c.StandbyFloor ==
                    (c.BankId == 2 && c.CarId == 1 ? 0 : c.Slot)), "The restored morning plans diverged.");
        }));

        cases.Add(("Multi-shaft: fourth shaft blocks a hidden stop atomically, hours-only keeps each route", () =>
        {
            var world = Tower(10);
            var t = new TransportSystem(world, clockOriginSeconds: 8 * 3600);
            Pass(t.InstallBank(local.Definition(1, 4, 0, 10, 2, [], carsPerShaft: 8)));
            Pass(t.InstallBank(express.Definition(2, 26, 0, 10, 2, [], carsPerShaft: 8)));
            Pass(t.InstallBank(local.Definition(3, 60, 0, 6, 1, [], carsPerShaft: 8)));
            (int, int)[] good = [(1, 2), (2, 1), (2, 2)];
            (int, int)[] all = [.. good, (3, 1)];
            foreach (var c in t.Cars.Where(c => c.BankId == 1 && c.ShaftId == 1))
            {
                var route = new StopSchedule([0, 1], [0, 2], [0, 3], [0, c.Slot == 8 ? 9 : 4]);
                Pass(t.ConfigureCar(1, c.CarId, route.Morning, null,
                    new(1, 2, 3, null), route, serviceSchedule: daytime));
            }
            Pass(t.ConfigureCar(3, 1, [0, 2, 5], 5));
            var before = Save(t);
            var review = t.PreviewCopyShaftsSettings(1, 1, all);
            var last = review.Reviews.Single(r => r.BankId == 3);
            Check(!review.Success && review.Reviews.Count(r => r.Preview.Success) == 3 &&
                !last.Preview.Success && last.Preview.Message.Contains("Car 8") &&
                last.Preview.Message.Contains("Night") && last.Preview.Message.Contains("9") &&
                !t.CopyShaftsSettings(1, 1, all).Success && before == Save(t),
                "A missing F9 in the last recipient's hidden period was not atomic or not identified.");
            Check(!t.CopyShaftsSettings(1, 1, all, fields: ["stops"]).Success && before == Save(t),
                "A retained incompatible standby choice partially overwrote other shafts.");
            var version = t.TopologyVersion;
            Pass(t.CopyShaftsSettings(1, 1, all, fields: ["service"]));
            Check(t.TopologyVersion == version && t.Cars.All(c => c.ServiceSchedule == daytime) &&
                Car(t, 3, 1, 1) is { StandbyFloor: 5, StopSchedule: null } &&
                Car(t, 3, 1, 1).Stops.SequenceEqual([0, 2, 5]), "A future-only edit invalidated today's routes.");
            Pass(t.CopyShaftsSettings(1, 1, good));
            Check(t.TopologyVersion == version + 1 && Car(t, 3, 1, 1).StandbyFloor == 5 &&
                t.Cars.Where(c => c.BankId != 3).All(c => c.StopSchedule != null),
                "An unchecked shaft blocked or received the corrected request.");
        }));

        cases.Add(("Multi-shaft: sparse 8/6/4 rosters keep slot numbers, Car 6 reaches all 18", () =>
        {
            var world = Tower(9);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, 4, 0, 9, 2, [], carsPerShaft: 8)));
            Pass(t.InstallBank(local.Definition(2, 24, 0, 9, 1, [], carsPerShaft: 7)));
            Pass(t.InstallBank(local.Definition(3, 44, 0, 9, 1, [], carsPerShaft: 4)));
            Pass(t.RemoveManagedCar(2, Car(t, 2, 1, 3).CarId));
            (int, int)[] targets = [(1, 2), (2, 1), (3, 1)];
            foreach (var c in t.Cars.Where(c => c.BankId == 1 && c.ShaftId == 1))
                Pass(t.ConfigureCar(1, c.CarId, [0, c.Slot], c.Slot, serviceSchedule: c.Slot == 6 ? daytime : null));
            Check(t.PreviewCopyShaftsSettings(1, 1, targets).RecipientCount == 18, "Skipped a sparse source match.");
            Pass(t.RemoveManagedCar(1, Car(t, 1, 1, 2).CarId));
            var ids = t.Cars.Select(c => (c.BankId, c.ShaftId, c.Slot, c.CarId)).ToArray();
            var review = t.PreviewCopyShaftsSettings(1, 1, targets);
            var north = review.Reviews.Single(r => r.BankId == 2).Preview;
            Check(review.Success && review.RecipientCount == 15 &&
                review.Reviews.All(r => r.Preview.KeptSlots.SequenceEqual([2])) &&
                north.RecipientSlots.SequenceEqual([1, 4, 5, 6, 7]) && north.UnmatchedSlots.SequenceEqual([3, 8]) &&
                north.Coverage.Single(c => c.Period == StandbyPeriod.Night) is { Cars: 5, Floors.Length: 10 },
                "A gap shifted a template or dropped coverage from an unchanged car.");
            Pass(t.CopyShaftsSettings(1, 1, targets));
            Check(t.Cars.All(c => c.Slot == 2 ? c.Stops.Length == 10 && c.StandbyFloor == null :
                c.Stops.SequenceEqual([0, c.Slot]) && c.StandbyFloor == c.Slot), "Wrong sparse slot pairing.");
            int source = Car(t, 1, 1, 6).CarId;
            var all = t.PreviewCopyShaftsSettings(1, 1, targets, "one_to_all", source);
            Check(all.Success && all.RecipientCount == 18 && all.Reviews.All(r => r.Preview.KeptSlots.Length == 0 &&
                r.Preview.Coverage.Single(c => c.Period == StandbyPeriod.Night) is { Cars: 0, Floors.Length: 0 } night &&
                night.LostFloors.Length == 10), "Car 6 did not close every selected shaft for Night.");
            Pass(t.CopyShaftsSettings(1, 1, targets, "one_to_all", source));
            Check(ids.SequenceEqual(t.Cars.Select(c => (c.BankId, c.ShaftId, c.Slot, c.CarId))) &&
                t.Cars.Where(c => targets.Contains((c.BankId, c.ShaftId))).All(c =>
                    c.ScheduledOff && c.StandbyFloor == 6 && c.Stops.SequenceEqual([0, 6])),
                "Single-car mode changed the roster or skipped a shaft without its own Car 6.");
        }));

        cases.Add(("Multi-shaft: reject invalid selectors, duplicates, empty shafts and disjoint slots", () =>
        {
            var world = Tower(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, 4, 0, 5, 3, [], carsPerShaft: 2)));
            Pass(t.InstallBank(local.Definition(2, 42, 0, 5, 1, [])));
            Pass(t.RemoveManagedCar(1, 1));
            foreach (var c in t.Cars.Where(c => c.BankId == 1 && c.ShaftId == 3))
                Pass(t.RemoveManagedCar(1, c.CarId));
            int source = Car(t, 1, 1, 2).CarId;
            var before = Save(t);
            void Reject((int, int)[]? destinations, string mode = "matching", int? lane = null, string[]? fields = null)
            {
                Check(!t.PreviewCopyShaftsSettings(1, 1, destinations, mode, lane, fields).Success &&
                    !t.CopyShaftsSettings(1, 1, destinations, mode, lane, fields).Success && before == Save(t),
                    "A malformed or partially invalid selection was accepted or mutated existing routes.");
            }
            Reject(null);
            Reject([]);
            Reject([(1, 2), (1, 2)]);
            Reject([(1, 2), (1, 1)]);
            Reject([(1, 2), (1, 3)]);
            Reject([(1, 2), (1, 0)]);
            Reject([(1, 2), (0, 1)]);
            Reject([(1, 2), (99, 1)]);
            Reject([(1, 2), (2, 1)]); // second destination has only slot 1, source has only slot 2
            Reject([(1, 2)], "one_to_all");
            Reject([(1, 2)], "one_to_all", 1);
            Reject([(1, 2)], "one_to_all", 2);
            Reject([(1, 2)], "matching", 2);
            Reject([(1, 2)], "wrong", source);
            foreach (var fields in new string[][] { [], ["stops", "stops"], ["capacity"], ["service", ""] })
                Reject([(1, 2)], fields: fields);
            Check(!t.CopyShaftsSettings(1, 3, [(1, 2)]).Success && !t.CopyShaftsSettings(99, 1, [(1, 2)]).Success &&
                Save(t) == before, "An empty or unknown source was used.");
            Pass(t.CopyShaftsSettings(1, 1, [(1, 2), (2, 1)], "one_to_all", source));
            Check(t.PreviewCopyShaftsSettings(1, 1, [(1, 2)]).RecipientCount == 1,
                "A single valid shaft could not be selected.");
        }));

        cases.Add(("Multi-shaft: revoked landing after review blocks all wings until the express shaft extends", () =>
        {
            var world = Tower(0);
            Pass(world.BuildFloor(-1));
            for (int level = 1; level <= 5; level++)
            foreach (int x in new[] { 0, 40, 80 }) Pass(world.BuildFloorSpan(level, x, x + 12));
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, 4, -1, 5, 1, [])));
            Pass(t.InstallBank(express.Definition(2, 42, -1, 5, 2, [])));
            Pass(t.InstallBank(express.Definition(3, 82, -1, 5, 1, [])));
            int[] stops = [-1, 0, 1, 2, 3, 4, 5];
            Pass(t.ConfigureCar(1, 1, stops, null));
            Pass(t.ConfigureCar(3, 1, [-1, 0], null));
            (int, int)[] targets = [(3, 1), (2, 2), (2, 1)];
            Check(t.PreviewCopyShaftsSettings(1, 1, targets).Success, "Initial wing approval failed.");
            Pass(t.ResizeBank(3, -1, 4, world.FloorCostMinor));
            var before = Save(t);
            var rejected = t.CopyShaftsSettings(1, 1, targets);
            Check(!rejected.Success && rejected.Message.Contains("F5") && before == Save(t) &&
                !t.AvailableCarLandings(3, 1).Contains(5),
                "A stale approval added F5 or partially wrote the other parallel shafts.");
            Pass(t.ResizeBank(3, -1, 5, world.FloorCostMinor));
            Pass(t.CopyShaftsSettings(1, 1, targets));
            t = Reload(world, t);
            Check(t.Cars.All(c => c.Stops.SequenceEqual(stops)), "A signed or adjacent approved stop was lost.");
            Pass(t.RequestJourney(1, -1, 82, 5, 82));
            Advance(t, 21);
            Check(t.JourneyFor(1) is { State: JourneyState.Riding, BankId: 3 } &&
                Car(t, 3, 1, 1) is { State: CarState.Unloading, Floor: 5 },
                "The route selected the wrong wing or delayed arrival for unused stops.");
            Advance(t, 22);
            Check(t.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 5, X: 82 },
                "The six-floor ride did not use standard elevator timing.");
        }));

        cases.Add(("Multi-shaft: a pending route transfers to legacy service lifts without narrowing permissions", () =>
        {
            var world = Tower(10);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(express.Definition(1, 4, 0, 10, 1, [], carsPerShaft: 2)));
            Pass(t.InstallBank(new(2, 40, 0, 10, [0, 2, 5, 10], 4, 6, 2, true,
                AdditionalShafts: [new(2, 41)], TypeId: "service")));
            Pass(t.ConfigureCar(1, 1, [0, 2], null));
            Pass(t.RequestJourney(1, 0, 4, 10, 4));
            Advance(t, 12);
            Pass(t.CopyCarSettings(1, 1));
            var moving = Car(t, 1, 1, 2);
            Check(moving is { Changing: true, PassengerCount: 1 } && moving.RunningStops.SequenceEqual([0, 10]),
                "Fixture requires an occupied source on its old route.");
            (int, int)[] targets = [(2, 1), (2, 2)];
            Pass(t.CopyShaftsSettings(1, 1, targets, "one_to_all", moving.CarId));
            t = Reload(world, t);
            Check(t.Cars.Where(c => c.BankId == 2).All(c => c.Capacity == 4 && c.Stops.SequenceEqual([0, 2])) &&
                Car(t, 1, 1, 2).RemainingTicks == moving.RemainingTicks, "Copy used temporary stops or changed equipment.");
            Advance(t, 30);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived, "The original passenger lost the destination.");
            Pass(t.ConfigureCar(1, 1, [0, 5, 10], null));
            Pass(t.CopyShaftsSettings(1, 1, targets, "one_to_all", 1));
            Pass(t.SetBankOutOfService(1, true));
            Check(t.Cars.Where(c => c.BankId == 2).All(c => c.Stops.SequenceEqual([0, 5, 10])) &&
                t.CanReach(0, 40, 10, 40, service: true) && !t.CanReach(0, 40, 10, 40),
                "Legacy landings were lost or original service-only access changed.");
        }));

        cases.Add(("Multi-shaft: reversing busy targets across four workers preserves riders, queues and power", () =>
        {
            var world = Tower(10);
            var serial = new TransportSystem(world);
            Pass(serial.InstallBank(express.Definition(1, 4, 0, 10, 3, [], carsPerShaft: 4)));
            Pass(serial.InstallBank(express.Definition(2, 40, 0, 10, 3, [], carsPerShaft: 4)));
            Advance(serial, 7);
            for (int id = 1; id <= 792; id++)
            {
                int bay = id <= 396 ? 4 : 40;
                Pass(serial.RequestJourney(id, 0, bay, 10, bay));
            }
            var parallel = Reload(world, serial);
            var first = new List<(long Id, long Tick, int Wait)>();
            var second = new List<(long Id, long Tick, int Wait)>();
            serial.JourneyFinished += (id, wait, _, arrived) => { if (arrived) first.Add((id, serial.CurrentTick, wait)); };
            parallel.JourneyFinished += (id, wait, _, arrived) => { if (arrived) second.Add((id, parallel.CurrentTick, wait)); };
            using var pool = new TowerWorkerPool(4);
            void CompareAt(int tick)
            {
                Advance(serial, tick);
                pool.TryCoordinate(() => Advance(parallel, tick))!.GetAwaiter().GetResult();
                Check(Save(serial) == Save(parallel), $"Workers or target order changed the snapshot at tick {tick}.");
            }

            CompareAt(22);
            Check(serial.Metrics is { Riding: 768, Waiting: 24 }, "Expected 24 full express cars with overflow.");
            (int, int)[] targets = [(1, 2), (2, 1), (2, 2)];
            foreach (var run in new[] { serial, parallel })
            {
                var before = run.Cars;
                foreach (var c in before.Where(c => c.BankId == 1 && c.ShaftId == 1))
                    Pass(run.ConfigureCar(1, c.CarId, c.Stops, null, serviceSchedule: daytime));
                var version = run.TopologyVersion;
                Pass(run.CopyShaftsSettings(1, 1, run == serial ? targets : targets.Reverse().ToArray(),
                    fields: ["service"]));
                Check(run.TopologyVersion == version + 1 && run.Drives().Count() == 24 &&
                    run.Cars.Zip(before).All(pair => pair.First.RemainingTicks == pair.Second.RemainingTicks &&
                        pair.First.PassengerIds.SequenceEqual(pair.Second.PassengerIds)),
                    "Immediate Off interrupted passengers, cut power early or published multiple networks.");
            }
            CompareAt(22);
            CompareAt(48);
            Check(serial.Drives().Count() == 8 && serial.Cars.Where(c => c.ShaftId != 3)
                .All(c => c.ScheduledOff && c.PassengerCount == 0), "Empty Off cars kept drawing drive power.");
            // Some reassigned passengers cross the hall to the other bank.
            // Check their queue ages after the walk and before the next pickup.
            CompareAt(63);
            var waiting = serial.Journeys.Where(j => j.State == JourneyState.Waiting).ToArray();
            Check(waiting.Length == 24 && waiting.All(j => j.WaitSinceTick == 7 &&
                serial.Cars.Any(c => c.BankId == j.BankId && c.ShaftId == 3 && c.CarId == j.CarId)),
                "Reassigned calls lost their original age or remained on a closing shaft.");
            CompareAt(82);
            CompareAt(145);
            Check(first.Count == 792 && first.Select(r => r.Id).Distinct().Count() == 792 &&
                first.SequenceEqual(second) && serial.Metrics is { WaitSampleCount: 792, AbandonedTrips: 0 },
                "Passenger arrivals, ages or ownership differed between worker counts.");
        }));
    }

    private static CarView Car(TransportSystem t, int bank, int shaft, int slot) =>
        t.Cars.Single(c => c.BankId == bank && c.ShaftId == shaft && c.Slot == slot);

    private static string Settings(CarView c) => JsonSerializer.Serialize(new
        { c.Stops, c.StandbyFloor, c.StopSchedule, c.StandbySchedule, c.ServiceSchedule, c.ScheduledOff });

    private static void Advance(TransportSystem t, int tick)
    {
        while (t.CurrentTick < tick) t.Step(t.CurrentTick + 1);
    }

    private static string Save(TransportSystem t) => JsonSerializer.Serialize(t.CaptureSnapshot());

    private static TransportSystem Reload(ConstructionWorld world, TransportSystem t, int origin = 0, int day = 86_400) =>
        TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!,
            clockOriginSeconds: origin, ticksPerDay: day);

    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
