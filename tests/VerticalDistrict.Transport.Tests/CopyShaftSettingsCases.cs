using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class CopyShaftSettingsCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        const int west = 4, east = 40;
        var local = HighCapacityLift.Large;
        var express = HighCapacityLift.ExpressLarge;
        var officeHours = new ServiceSchedule(true, true, true, false);

        ConstructionWorld Tower(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top + 1; floor++) Pass(world.BuildFloor(floor));
            return world;
        }

        cases.Add(("Shaft copy: a displaced hall call waits through a closure and resumes in its original place", () =>
        {
            const int origin = 6 * 3600 - 480;
            var world = Tower(4);
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(new(1, west, 0, 1, [0, 1])));
            Pass(t.InstallBank(new(2, east, 0, 4, [0, 2, 4], 4, 10, 4)));
            Pass(t.ConfigureCar(1, 1, [0, 1], null, serviceSchedule: officeHours));
            Advance(t, 7);
            Pass(t.RequestJourney(1, 0, east, 4, east));
            Advance(t, 9);
            Check(t.JourneyFor(1) is { State: JourneyState.Waiting, CarId: 1 }, "Missing initial call.");
            Pass(t.CopyShaftSettings(1, 1, 2, 1, fields: ["service"]));
            Advance(t, 400);
            t = Reload(world, t, origin);
            Check(t.JourneyFor(1) is { State: JourneyState.Waiting, CarId: null, WaitSinceTick: 7, NextStopFloor: 4 }
                && t.Metrics.AbandonedTrips == 0, "A closed shaft lost its existing queue.");
            Advance(t, 480);
            t = Reload(world, t, origin);
            Check(t.JourneyFor(1) is { State: JourneyState.Waiting, CarId: 1, WaitSinceTick: 7 }, "Lost priority on reopening.");
            Advance(t, 580);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived && t.Metrics is { WaitSampleCount: 1, AverageWaitTicks: > 470 },
                "The resumed passenger must finish with exactly one wait sample.");
        }));

        cases.Add(("Shaft copy: eight individual plans remain independent across midnight, saves and edits", () =>
        {
            const int origin = 86_340, day = 1440;
            var world = Tower(24);
            var t = new TransportSystem(world, clockOriginSeconds: origin, ticksPerDay: day);
            Pass(t.InstallBank(local.Definition(1, west, 0, 24, 2, [], carsPerShaft: 8)));
            for (int i = 1; i <= 8; i++)
            {
                var route = new StopSchedule([0, i], [0, i + 8], [0, i, 24], [0, i + 16]);
                Pass(t.ConfigureCar(1, Car(t, 1, 1, i).CarId, route.Night, null,
                    new(i, i + 8, 0, null), route, serviceSchedule: i % 2 == 0 ? officeHours : null));
            }
            var before = Save(t);
            var roster = t.Cars.Select(c => (c.BankId, c.ShaftId, c.CarId, c.Slot, c.X, c.Capacity)).ToArray();
            string West() => JsonSerializer.Serialize(t.Cars.Where(c => c.ShaftId == 1));
            var original = West();
            var review = t.PreviewCopyShaftSettings(1, 1, 1, 2);
            Check(review.Success && review.RecipientSlots.SequenceEqual(Enumerable.Range(1, 8)) &&
                review.KeptSlots.Length == 0 && review.UnmatchedSlots.Length == 0 &&
                review.Coverage.Single(c => c.Period == StandbyPeriod.Night).Cars == 4 &&
                Save(t) == before, "Review mutated a car, omitted a recipient or miscounted closures.");
            long cash = world.CashMinor;
            int entries = world.Ledger.Count;
            Pass(t.CopyShaftSettings(1, 1, 1, 2));
            Check(original == West() && cash == world.CashMinor && entries == world.Ledger.Count &&
                roster.SequenceEqual(t.Cars.Select(c => (c.BankId, c.ShaftId, c.CarId, c.Slot, c.X, c.Capacity))),
                "Copy changed the roster, source, equipment or ledger.");
            for (int i = 1; i <= 8; i++)
                Check(Settings(Car(t, 1, 1, i)) == Settings(Car(t, 1, 2, i)), $"Unexpected plan for Car {i}.");

            // Neither mutable report arrays nor subsequent edits bind the two shafts together.
            Car(t, 1, 2, 1).StopSchedule!.Morning[1] = 24;
            Check(Car(t, 1, 1, 1).StopSchedule!.Morning[1] == 1, "The report shared arrays across shafts.");
            Pass(t.ConfigureCar(1, Car(t, 1, 1, 1).CarId, [0, 24], null, allDayStops: true));
            Pass(t.ConfigureCar(1, Car(t, 1, 2, 2).CarId, [0, 18], null, allDayService: true));
            Advance(t, 1);
            t = Reload(world, t, origin, day);
            Check(t.StandbyTime == "00:00" && Car(t, 1, 1, 2).ScheduledOff && !Car(t, 1, 2, 2).ScheduledOff &&
                Car(t, 1, 2, 1).Stops.SequenceEqual([0, 17]), "An independent change leaked across shafts.");
            Advance(t, 361);
            Check(t.StandbyTime == "06:00" && t.Cars.Where(c => c.ShaftId == 2).All(c =>
                !c.ScheduledOff && c.Stops.SequenceEqual([0, c.Slot]) &&
                c.StandbyFloor == (c.Slot == 2 ? null : c.Slot)), "Saved morning settings did not activate.");
        }));

        cases.Add(("Shaft copy: matching 1/3/6 to 1/2/3/8 keeps gaps and counts unchanged and suspended cars", () =>
        {
            var world = Tower(8);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, west, 0, 8, 2, [], carsPerShaft: 8)));
            foreach (var c in t.Cars)
                if (c.ShaftId == 1 ? c.Slot is not (1 or 3 or 6) : c.Slot is not (1 or 2 or 3 or 8))
                    Pass(t.RemoveManagedCar(1, c.CarId));
            foreach (var c in t.Cars)
            {
                int stop = c.ShaftId == 1 ? c.Slot : c.Slot switch { 1 => 4, 3 => 5, _ => c.Slot };
                Pass(t.ConfigureCar(1, c.CarId, [0, stop], stop,
                    serviceSchedule: c.Slot == 6 ? officeHours : null));
            }
            Pass(t.SetCarOutOfService(1, Car(t, 1, 2, 2).CarId, true));
            var original = t.Cars.ToDictionary(c => c.CarId, c => JsonSerializer.Serialize(c));
            var match = t.PreviewCopyShaftSettings(1, 1, 1, 2);
            Check(match.Success && match.RecipientSlots.SequenceEqual([1, 3]) &&
                match.KeptSlots.SequenceEqual([2, 8]) && match.UnmatchedSlots.SequenceEqual([6]) &&
                match.Coverage.Length == 4 && match.Coverage.All(c => c.Cars == 3 &&
                    c.Floors.SequenceEqual([0, 1, 3, 8]) && c.LostFloors.SequenceEqual([4, 5])),
                "Matching used list positions or counted suspended coverage.");
            Pass(t.CopyShaftSettings(1, 1, 1, 2));
            Check(t.Cars.All(c => c.ShaftId == 2 && c.Slot is 1 or 3
                ? c.Stops.SequenceEqual([0, c.Slot]) && c.StandbyFloor == c.Slot
                : JsonSerializer.Serialize(c) == original[c.CarId]), "An unmatched car was edited.");

            int source = Car(t, 1, 1, 6).CarId;
            Check(source != 6 && !t.CopyShaftSettings(1, 1, 1, 2, "one_to_all", 6).Success,
                "A slot number or another shaft's lane was accepted as the source handle.");
            var all = t.PreviewCopyShaftSettings(1, 1, 1, 2, "one_to_all", source);
            var night = all.Coverage.Single(c => c.Period == StandbyPeriod.Night);
            Check(all.Success && all.RecipientSlots.SequenceEqual([1, 2, 3, 8]) && all.KeptSlots.Length == 0 &&
                night.Cars == 0 && night.Floors.Length == 0 && night.LostFloors.SequenceEqual([0, 1, 3, 8]),
                "Single-car mode did not warn about a full closure.");
            Pass(t.CopyShaftSettings(1, 1, 1, 2, "one_to_all", source));
            Check(t.Cars.Select(c => c.CarId).SequenceEqual(original.Keys) && t.Cars.Where(c => c.ShaftId == 2)
                .All(c => c.StandbyFloor == 6 && c.ScheduledOff && c.Suspended == (c.Slot == 2)),
                "Single-car copy changed IDs, missed a car or transferred a suspension.");
        }));

        cases.Add(("Shaft copy: invalid requests, empty shafts, no equal slots and a stale preview are harmless", () =>
        {
            var world = Tower(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, west, 0, 5, 3, [], carsPerShaft: 2)));
            void Reject(int bank, int from, int toBank, int to, string mode = "matching", int? car = null,
                string[]? fields = null)
            {
                var before = Save(t);
                Check(!t.PreviewCopyShaftSettings(bank, from, toBank, to, mode, car, fields).Success &&
                    !t.CopyShaftSettings(bank, from, toBank, to, mode, car, fields).Success && before == Save(t),
                    $"Invalid shaft request applied: {bank}/{from} to {toBank}/{to}, {mode}.");
            }
            Reject(1, 1, 1, 1);
            Reject(2, 1, 1, 2);
            Reject(1, 1, 2, 1);
            Reject(1, 0, 1, 2);
            Reject(1, 1, 1, 4);
            Reject(1, 1, 1, 2, "one_to_all");
            Reject(1, 1, 1, 2, "one_to_all", 99);
            Reject(1, 1, 1, 2, "one_to_all", 2);
            Reject(1, 1, 1, 2, "other");
            foreach (var invalid in new string[][] { [], ["service", "service"], ["speed"], ["stops", ""] })
                Reject(1, 1, 1, 2, fields: invalid);
            Check(t.PreviewCopyShaftSettings(1, 1, 1, 2).Success, "The original pairing was invalid.");
            Pass(t.RemoveManagedCar(1, Car(t, 1, 1, 1).CarId));
            Pass(t.RemoveManagedCar(1, Car(t, 1, 2, 2).CarId));
            foreach (var c in t.Cars.Where(c => c.ShaftId == 3)) Pass(t.RemoveManagedCar(1, c.CarId));
            Reject(1, 1, 1, 2);
            Reject(1, 1, 1, 3);
            Reject(1, 3, 1, 2);
            Pass(t.CopyShaftSettings(1, 1, 1, 2, "one_to_all", Car(t, 1, 1, 2).CarId));
        }));

        cases.Add(("Shaft copy: an unavailable Night stop on Car 8 rolls back every express landing", () =>
        {
            var world = Tower(9);
            var t = new TransportSystem(world, clockOriginSeconds: 8 * 3600);
            Pass(t.InstallBank(local.Definition(1, west, 0, 9, 1, [], carsPerShaft: 8)));
            Pass(t.InstallBank(express.Definition(2, east, 0, 8, 1, [], carsPerShaft: 8)));
            foreach (var source in t.Cars.Where(c => c.BankId == 1))
            {
                var routes = new StopSchedule([0, 1, 2], [0, 3, 4], [0, 5, 6], [0, 7, source.Slot == 8 ? 9 : 8]);
                Pass(t.ConfigureCar(1, source.CarId, routes.Morning, null,
                    stopSchedule: routes, serviceSchedule: officeHours));
            }
            var before = Save(t);
            string Landings() => JsonSerializer.Serialize(t.Cars.Where(c => c.BankId == 2)
                .Select(c => t.AvailableCarLandings(2, c.CarId)));
            var approved = Landings();
            var review = t.PreviewCopyShaftSettings(1, 1, 2, 1);
            var result = t.CopyShaftSettings(1, 1, 2, 1);
            foreach (var message in new[] { review.Message, result.Message })
                Check(message.Contains("Car 8") && message.Contains("Night") && message.Contains("9"),
                    $"The last invalid stop was not identified: {message}");
            Check(!review.Success && !result.Success && Save(t) == before && Landings() == approved,
                "Invalid Night stop partially committed the first seven plans or approved landings.");
        }));

        cases.Add(("Shaft copy: validate KEEP against every period and copy service between disjoint zones", () =>
        {
            var world = Tower(32);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, west, 0, 24, 1, [])));
            Pass(t.InstallBank(express.Definition(2, east, 0, 24, 1, [])));
            Pass(t.InstallBank(local.Definition(3, 75, 25, 32, 1, [])));
            var routes = new StopSchedule([0, 1, 2], [0, 1, 5], [0, 4, 6], [0, 9, 12]);
            Pass(t.ConfigureCar(1, 1, routes.Night, null, new(1, null, 4, 9), routes, serviceSchedule: officeHours));
            Pass(t.ConfigureCar(2, 1, [0, 1, 4, 24], null, new(null, null, null, 24)));
            Pass(t.ConfigureCar(3, 1, [25, 28, 32], 28));
            var before = Save(t);
            foreach (var fields in new string[][] { ["stops"], ["standby"] })
            {
                var preview = t.PreviewCopyShaftSettings(1, 1, 2, 1, fields: fields);
                Check(!preview.Success && preview.Message.Contains("Night") &&
                    !t.CopyShaftSettings(1, 1, 2, 1, fields: fields).Success && Save(t) == before,
                    "Partial copy silently discarded a hidden standby conflict.");
            }
            Pass(t.CopyShaftSettings(1, 1, 2, 1, fields: ["stops", "standby"]));
            Check(Car(t, 2, 1, 1) is { StandbyFloor: 9, ServiceSchedule: null, ScheduledOff: false } &&
                Car(t, 2, 1, 1).Stops.SequenceEqual(routes.Night), "Copying both floor groups changed service.");
            Pass(t.CopyShaftSettings(1, 1, 3, 1, fields: ["service"]));
            Check(Car(t, 3, 1, 1) is { StandbyFloor: 28, ScheduledOff: true } &&
                Car(t, 3, 1, 1).Stops.SequenceEqual([25, 28, 32]), "The hotel inherited the office floor groups.");
            Pass(t.CopyShaftSettings(2, 1, 3, 1, fields: ["service"]));
            Check(Car(t, 3, 1, 1).ServiceSchedule == null, "All-day On did not clear the closure.");
        }));

        cases.Add(("Shaft copy: legacy service cars can narrow and restore the original landings", () =>
        {
            var world = Tower(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, west, 0, 5, 1, [], carsPerShaft: 2)));
            Pass(t.InstallBank(new(2, east, 0, 5, [0, 1, 2, 3, 4, 5], 4, 6, 2, true, TypeId: "service")));
            Pass(t.AddManagedCar(2, 1));
            Pass(t.ConfigureCar(1, 1, [0, 3], 3));
            Pass(t.ConfigureCar(1, Car(t, 1, 1, 2).CarId, [0, 5], 5));
            Pass(t.CopyShaftSettings(1, 1, 2, 1));
            t = Reload(world, t);
            Check(Car(t, 2, 1, 1) is { Capacity: 4, StandbyFloor: 3 } &&
                Car(t, 2, 1, 2) is { CarId: 2, Capacity: 4, StandbyFloor: 5 } &&
                t.AvailableCarLandings(2, 2).SequenceEqual(Enumerable.Range(0, 6)),
                "Destination IDs, equipment or original landings changed.");
            Pass(t.ConfigureCar(1, 1, [0, 1, 2, 4], null));
            Pass(t.CopyShaftSettings(1, 1, 2, 1, "one_to_all", 1));
            Pass(t.SetBankOutOfService(1, true));
            Check(t.Cars.Where(c => c.BankId == 2).All(c => c.Stops.SequenceEqual([0, 1, 2, 4])) &&
                !t.CanReach(0, east, 1, east) && t.CanReach(0, east, 1, east, service: true),
                "A previously narrowed service landing could not reopen.");
            Check(t.Banks.Single(b => b.Definition.Id == 2).Definition is
                { ServiceOnly: true, TravelTicksPerFloor: 6, DoorTicks: 2 }, "Copy replaced service equipment.");
        }));

        cases.Add(("Shaft copy: consecutive express stops in separate wings use signed levels and destination timing", () =>
        {
            var world = Tower(0);
            Pass(world.BuildFloor(-1));
            for (int i = 2; i <= 5; i++)
            {
                Pass(world.BuildFloorSpan(i, 0, 12));
                Pass(world.BuildFloorSpan(i, 36, 48));
            }
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, west, -1, 5, 1, [])));
            Pass(t.InstallBank(express.Definition(2, east, -1, 5, 1, [])));
            Pass(t.ConfigureCar(1, 1, [-1, 0, 1, 2, 3, 4], null));
            Pass(t.CopyShaftSettings(1, 1, 2, 1));
            t = Reload(world, t);
            Check(Car(t, 2, 1, 1).Stops.SequenceEqual([-1, 0, 1, 2, 3, 4]),
                "A signed floor or adjacent supported express stop was dropped.");
            Pass(t.RequestJourney(1, -1, east, 4, east));
            Advance(t, 7);
            Check(t.JourneyFor(1) is { BankId: 2, NextStopFloor: 4 } &&
                Car(t, 2, 1, 1) is { State: CarState.Traveling, TargetFloor: 0, RemainingTicks: 2, Capacity: 32 }
                && t.NextPassengerStop(2, 1) == (4, true),
                "The route selected the wrong wing or stopped at an unrequested floor.");
            Advance(t, 19);
            Check(t.JourneyFor(1)?.State == JourneyState.Riding, "Passenger left before unloading.");
            Advance(t, 20);
            Check(t.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 4, X: east },
                "Copied stops delayed the direct five-floor ride.");
        }));

        cases.Add(("Shaft copy: a source finishing an old ride transfers its pending fixed plan", () =>
        {
            var world = Tower(10);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(express.Definition(1, west, 0, 10, 1, [], carsPerShaft: 2)));
            Pass(t.InstallBank(local.Definition(2, east, 0, 10, 1, [])));
            Pass(t.ConfigureCar(1, 1, [0, 2], null));
            Pass(t.RequestJourney(1, 0, west, 10, west));
            Advance(t, 12);
            Pass(t.CopyCarSettings(1, 1));
            t = Reload(world, t);
            var source = Car(t, 1, 1, 2);
            Check(source is { Changing: true, StopSchedule: null, PassengerCount: 1 } &&
                source.Stops.SequenceEqual([0, 2]) && source.RunningStops.SequenceEqual([0, 10]),
                "Fixture did not leave the source finishing its old trip.");
            var preview = t.PreviewCopyShaftSettings(1, 1, 2, 1, "one_to_all", source.CarId);
            Check(preview.Success && preview.Coverage.All(c => c.Floors.SequenceEqual([0, 2])),
                "Source preview used temporary landings.");
            Pass(t.CopyShaftSettings(1, 1, 2, 1, "one_to_all", source.CarId));
            Check(Car(t, 2, 1, 1).RunningStops.SequenceEqual([0, 2]) &&
                JsonSerializer.Serialize(source) == JsonSerializer.Serialize(Car(t, 1, 1, 2)),
                "Copy moved the source or used the physical route.");
            Advance(t, 30);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived, "The original passenger missed the destination.");
        }));

        cases.Add(("Shaft copy: occupied lunch closure reroutes overflow identically on one and four workers", () =>
        {
            const int origin = 11 * 3600 - 25;
            var world = Tower(10);
            var serial = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(serial.InstallBank(express.Definition(1, west, 0, 10, 2, [], carsPerShaft: 8)));
            Pass(serial.InstallBank(express.Definition(2, east, 0, 10, 2, [], carsPerShaft: 8)));
            foreach (var c in serial.Cars.Where(c => c.BankId == 1 && c.ShaftId == 1))
                Pass(serial.ConfigureCar(1, c.CarId, c.Stops, null, serviceSchedule: new(true, false, true, true)));
            Advance(serial, 7);
            for (int id = 1; id <= 1056; id++)
            {
                int bay = id <= 528 ? west : east;
                Pass(serial.RequestJourney(id, 0, bay, 10, bay));
            }
            var parallel = Reload(world, serial, origin);
            var first = new List<(long Id, long Tick, int Wait)>();
            var second = new List<(long Id, long Tick, int Wait)>();
            serial.JourneyFinished += (id, wait, _, arrived) => { if (arrived) first.Add((id, serial.CurrentTick, wait)); };
            parallel.JourneyFinished += (id, wait, _, arrived) => { if (arrived) second.Add((id, parallel.CurrentTick, wait)); };
            using var pool = new TowerWorkerPool(4);
            void CompareAt(int tick)
            {
                Advance(serial, tick);
                pool.TryCoordinate(() => Advance(parallel, tick))!.GetAwaiter().GetResult();
                Check(Save(serial) == Save(parallel), $"Parallel copy diverged at {tick}.");
            }

            CompareAt(21);
            Check(serial.Metrics is { Riding: 1024, Waiting: 32 }, "All 32 cars should be full with 32 waiting.");
            foreach (var run in new[] { serial, parallel })
            {
                var before = run.Cars;
                Pass(run.CopyShaftSettings(1, 1, 2, 1));
                Check(run.Cars.Zip(before).All(pair => pair.First.RemainingTicks == pair.Second.RemainingTicks &&
                    pair.First.PassengerIds.SequenceEqual(pair.Second.PassengerIds)), "The copy interrupted a ride.");
            }
            CompareAt(30);
            var waiting = serial.Journeys.Where(j => j.State == JourneyState.Waiting).ToArray();
            Check(serial.Cars.Where(c => c.ShaftId == 1).All(c => c.ScheduledOff && c.PassengerCount == 32) &&
                waiting.Length == 32 && waiting.All(j => j.WaitSinceTick == 7 &&
                    serial.Cars.Any(c => c.BankId == j.BankId && c.ShaftId == 2 && c.CarId == j.CarId)),
                "Closing at lunch lost riders, reset queue ages or kept calls assigned to Off cars.");
            CompareAt(40);
            CompareAt(81);
            CompareAt(130);
            Check(first.Count == 1056 && first.Select(r => r.Id).Distinct().Count() == 1056 &&
                first.SequenceEqual(second) && serial.Metrics is { AbandonedTrips: 0, WaitSampleCount: 1056 },
                "Queue reassignment or passenger outcomes differed between worker counts.");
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
