using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class CopyCarSettingsCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        const int x = 4;
        var local = HighCapacityLift.Large;
        var express = HighCapacityLift.ExpressLarge;
        var officeHours = new ServiceSchedule(true, true, true, false);
        ConstructionWorld Tower(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int floor = 1; floor <= top + 1; floor++) Pass(world.BuildFloor(floor));
            return world;
        }

        cases.Add(("Copy settings: review all four bands and copy Car 6 only within its eight-car shaft", () =>
        {
            const int origin = 12 * 3600 + 30 * 60;
            var world = Tower(27);
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(local.Definition(1, x, 0, 27, 2, [], carsPerShaft: 8)));
            Pass(t.InstallBank(local.Definition(2, 40, 0, 27, 1, [], carsPerShaft: 2)));
            var plan = new StopSchedule(
                [0, 6, 12, 18, 24, 27], [0, 6, 12, 15, 16, 17, 18, 19, 20, 21, 24, 27],
                [0, 12, 18, 21, 22, 23, 24, 25, 26, 27], [0, 12, 24, 27]);
            var standby = new StandbySchedule(0, 18, 24, null);
            int source = Id(t, 6, shaft: 2);
            Pass(t.ConfigureCar(1, source, plan.Lunch, null, standby, plan, serviceSchedule: officeHours));
            var before = Save(t);
            var affected = t.Cars.Where(c => c.BankId == 1 && c.ShaftId == 2 && c.CarId != source)
                .Select(c => c.CarId).ToHashSet();
            string Unaffected() => JsonSerializer.Serialize(t.Cars.Where(c => c.BankId != 1 || !affected.Contains(c.CarId)));
            var untouched = Unaffected();
            var drives = t.Drives().ToArray();
            long balance = world.CashMinor;
            var review = t.PreviewCopyCarSettings(1, source);
            Check(review is { Success: true, ShaftId: 2, SourceSlot: 6 } &&
                review.RecipientSlots.SequenceEqual([1, 2, 3, 4, 5, 7, 8]) && review.Coverage.Length == 4,
                "Preview used bank-wide recipients or the wrong source.");
            foreach (var period in Enum.GetValues<StandbyPeriod>())
            {
                var band = review.Coverage.Single(c => c.Period == period);
                bool on = officeHours.For(period);
                int[] floors = on ? plan.For(period) : [];
                Check(band.Cars == (on ? 8 : 0) && band.Floors.SequenceEqual(floors) &&
                    band.LostFloors.SequenceEqual(Enumerable.Range(0, 28).Except(floors)),
                    $"Wrong {period} coverage or lost floors.");
            }
            Check(Save(t) == before, "Reviewing and cancelling changed the tower.");
            Pass(t.CopyCarSettings(1, source));
            Check(Unaffected() == untouched && world.CashMinor == balance && t.Drives().SequenceEqual(drives),
                "A copy modified the source, another shaft, the wiring or the balance.");
            t = Reload(world, t, origin);
            Check(t.Cars.Where(c => c.BankId == 1 && affected.Contains(c.CarId)).All(c =>
                c.Capacity == 24 && Same(c.StopSchedule, plan) && c.StandbySchedule == standby &&
                c.ServiceSchedule == officeHours && c.StandbyFloor == 18 && c.Stops.SequenceEqual(plan.Lunch)),
                "Reload lost timed stops, Hold or a scheduled closure.");

            // Neither editing the source nor changing the returned arrays may touch recipients.
            Pass(t.ConfigureCar(1, source, [0, 27], null, allDayStops: true, allDayService: true));
            t.Cars.Single(c => c.BankId == 1 && c.CarId == Id(t, 2, 2)).StopSchedule!.Lunch[0] = 999;
            Check(t.Cars.Where(c => c.BankId == 1 && affected.Contains(c.CarId)).All(c =>
                Same(c.StopSchedule, plan) && c.StandbySchedule == standby && c.ServiceSchedule == officeHours),
                "A copied car retained a live link to another car or the report.");
        }));

        cases.Add(("Copy settings: one-car shafts, missing slots, suspended source and invalid field sets", () =>
        {
            var world = Tower(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, x, 0, 5, 2, [])));
            var before = Save(t);
            Check(!t.PreviewCopyCarSettings(1, 1).Success && !t.CopyCarSettings(1, 1).Success && Save(t) == before,
                "A neighboring car was treated as a recipient.");
            for (int i = 0; i < 4; i++) Pass(t.AddManagedCar(1, 1));
            int removed = Id(t, 3);
            Pass(t.RemoveManagedCar(1, removed));
            int source = Id(t, 5);
            Pass(t.ConfigureCar(1, source, [0, 5], 5));
            Pass(t.SetCarOutOfService(1, source, true));
            before = Save(t);
            foreach (var invalid in new string[][] { [], ["stops", "stops"], ["capacity"], ["service", ""] })
                Check(!t.PreviewCopyCarSettings(1, source, invalid).Success &&
                    !t.CopyCarSettings(1, source, invalid).Success, "Invalid fields were accepted.");
            Check(!t.CopyCarSettings(1, removed).Success && !t.CopyCarSettings(2, source).Success &&
                Save(t) == before, "A rejected copy mutated a roster or the tower.");
            var review = t.PreviewCopyCarSettings(1, source);
            Check(review.Success && review.RecipientSlots.SequenceEqual([1, 2, 4]), "A vacancy was filled or slots renumbered.");
            Pass(t.CopyCarSettings(1, source));
            Check(t.Cars.Count(c => c.Suspended) == 1 && t.Cars.All(c => c.CarId != removed) &&
                t.Cars.Where(c => c.ShaftId == 1).All(c => c.Stops.SequenceEqual([0, 5]) && c.StandbyFloor == 5) &&
                t.Cars.Single(c => c.ShaftId == 2).StandbyFloor == null,
                "Copy moved a suspension, changed the other shaft or replaced the vacancy.");
        }));

        cases.Add(("Copy settings: hidden Off conflict rejects the batch and each KEEP group stays independent", () =>
        {
            var world = Tower(4);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(express.Definition(1, x, 0, 4, 1, [1, 2, 3], carsPerShaft: 3)));
            int second = Id(t, 2), third = Id(t, 3);
            var plan = new StopSchedule([0, 1, 2], [0, 2, 4], [0, 1, 2], [0, 2, 3]);
            var hours = new ServiceSchedule(true, true, false, true);
            Pass(t.ConfigureCar(1, 1, plan.Night, 2, stopSchedule: plan));
            Pass(t.ConfigureCar(1, third, [0, 1, 3], null, new(null, null, 3, null), serviceSchedule: hours));
            var before = Save(t);
            var conflict = t.PreviewCopyCarSettings(1, 1, ["stops"]);
            Check(!conflict.Success && conflict.Message.Contains("Evening", StringComparison.OrdinalIgnoreCase) &&
                conflict.Message.Contains("3") && !t.CopyCarSettings(1, 1, ["stops"]).Success &&
                !t.CopyCarSettings(1, 1, ["standby"]).Success && Save(t) == before,
                "A hidden floor conflict was missed or the first valid recipient was partially overwritten.");

            Pass(t.CopyCarSettings(1, 1, ["stops", "standby"]));
            Check(t.Cars.All(c => Same(c.StopSchedule, plan) && c.StandbyFloor == 2) &&
                t.Cars.Single(c => c.CarId == third).ServiceSchedule == hours, "Copying both floor groups altered service.");
            Pass(t.ConfigureCar(1, second, plan.Night, null));
            Pass(t.CopyCarSettings(1, second, ["standby"]));
            Check(t.Cars.All(c => c.StandbyFloor == null && Same(c.StopSchedule, plan)) &&
                t.Cars[2].ServiceSchedule == hours, "Hold was not copied independently.");
            Pass(t.ConfigureCar(1, 1, [0, 1], null, allDayStops: true));
            Pass(t.CopyCarSettings(1, 1, ["stops"]));
            Check(t.Cars.All(c => c.Stops.SequenceEqual([0, 1]) && c.StopSchedule == null) &&
                t.Cars[2].ServiceSchedule == hours, "Consecutive express stops failed or KEEP hours were lost.");
            Pass(t.CopyCarSettings(1, third, ["service"]));
            Check(t.Cars.All(c => c.ServiceSchedule == hours), "Hours-only copy failed.");
            Pass(t.ConfigureCar(1, second, [0, 1], null, allDayService: true));
            Pass(t.CopyCarSettings(1, second, ["service"]));
            Check(t.Cars.All(c => c.ServiceSchedule == null && c.Stops.SequenceEqual([0, 1])),
                "An all-day source did not clear previous closures.");
        }));

        cases.Add(("Copy settings: preserve an empty pickup door cycle and save at a shared landing during an outage", () =>
        {
            var world = Tower(4);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(new(1, x, 0, 4, [0, 2, 4], 4, 10, 2, false)));
            Pass(t.AddManagedCar(1, 1));
            Pass(t.ConfigureCar(1, 1, [0, 2], null));
            Pass(t.RequestJourney(1, 0, x, 4, x));
            t.Step(1);
            var opening = t.Cars[1];
            Check(opening is { State: CarState.Opening, PassengerCount: 0 }, "Expected a pickup door cycle.");
            Pass(t.CopyCarSettings(1, 1));
            t = Reload(world, t);
            Check(t.Cars[1].Changing && SameMotion(opening, t.Cars[1]), "Copy interrupted the pickup timer.");
            Pass(t.SetBankOutOfService(1, true));
            t = Reload(world, t);
            Check(t.Cars[1] is { Changing: false, IsOutOfService: true } && t.Cars[1].RunningStops.SequenceEqual([0, 2]),
                "Outage left a redundant pending change on a shared landing.");
        }));

        foreach (string type in new[] { "local", "service" })
        {
            cases.Add(($"Copy settings: a moving legacy {type} car finishes its ride before a fixed route takes over", () =>
            {
                var world = Tower(4);
                var t = new TransportSystem(world);
                bool duty = type == "service";
                Pass(t.InstallBank(new(1, x, 0, 4, [0, 2, 4], 4, 10, 2, duty, TypeId: type)));
                Pass(t.AddManagedCar(1, 1));
                Pass(t.ConfigureCar(1, 1, [0, 2], null));
                Pass(t.RequestJourney(1, 0, x, 2, x, service: duty));
                Pass(t.RequestJourney(2, 0, x, 4, x, service: duty));
                Advance(t, 12);
                Check(t.Cars.All(c => c is { State: CarState.Traveling, PassengerCount: 1 }),
                    "Both legacy cars must be occupied and moving.");
                var before = t.Cars[1];
                var source = JsonSerializer.Serialize(t.Cars[0]);
                Pass(t.CopyCarSettings(1, 1));
                var car = t.Cars[1];
                Check(JsonSerializer.Serialize(t.Cars[0]) == source && car is { Changing: true, StopSchedule: null }
                    && car.Stops.SequenceEqual([0, 2]) && car.RunningStops.SequenceEqual([0, 2, 4])
                    && SameMotion(before, car), "A copied fixed route interrupted a live ride.");
                var pending = t.PreviewCopyCarSettings(1, car.CarId);
                Check(pending.Success && pending.Coverage.All(c => c.Floors.SequenceEqual([0, 2])),
                    "A pending all-day source offered its old physical route.");
                t = Reload(world, t);
                Advance(t, 46);
                Check(t.JourneyFor(2)?.State == JourneyState.Riding && t.Cars[1].TargetFloor == 4,
                    "The legacy car no longer followed its original travel timing.");
                Advance(t, 90);
                Check(t.Journeys.All(j => j.State == JourneyState.Arrived) &&
                    t.Cars[1] is { Changing: false, StopSchedule: null, Floor: 2 } &&
                    t.Cars[1].RunningStops.SequenceEqual([0, 2]) && !t.CanReach(0, x, 4, x, service: duty),
                    "The fixed route failed to activate as all-day service after unloading.");
            }));
        }

        cases.Add(("Copy settings: use intended timed stops from a moving source already changing routes", () =>
        {
            var world = Tower(10);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(express.Definition(1, x, 0, 10, 1, [5], carsPerShaft: 2)));
            Pass(t.RequestJourney(1, 0, x, 10, x));
            Pass(t.RequestJourney(2, 0, x, 5, x));
            Advance(t, 200);
            var plan = new StopSchedule([0, 1, 2], [0, 3, 5], [0, 7, 9], [0, 1, 4]);
            Pass(t.ConfigureCar(1, 1, plan.Night, null, stopSchedule: plan));
            var before = t.Cars;
            Check(before[0].Changing && before.All(c => c is { State: CarState.Traveling, PassengerCount: 1 }),
                "Source must still be finishing a ride.");
            Pass(t.CopyCarSettings(1, 1, ["stops"]));
            Check(t.Cars.All(c => c.Changing && Same(c.StopSchedule, plan) && c.Stops.SequenceEqual(plan.Night) &&
                c.RunningStops.SequenceEqual([0, 5, 10]) && SameMotion(before.Single(b => b.CarId == c.CarId), c)),
                "Copy used temporary stops or changed the timing of an occupied car.");
            var restored = Reload(world, t);
            foreach (var run in new[] { t, restored })
            {
                Advance(run, 280);
                Check(run.JourneyFor(1)?.State == JourneyState.Riding && run.JourneyFor(2)?.State == JourneyState.Arrived,
                    "Intermediate alighting changed.");
                Advance(run, 560);
                Check(run.JourneyFor(1)?.State == JourneyState.Arrived, "The longer ride did not finish on time.");
                Advance(run, 700);
                Check(run.Cars.All(c => !c.Changing && c.Floor == 4 && c.RunningStops.SequenceEqual(plan.Night)),
                    "Cars did not enter the intended service zone.");
            }
            Check(Save(t) == Save(restored), "Timed recipients diverged after restoring active rides.");
        }));

        cases.Add(("Copy settings: Off drains occupied service and defers empty movement until morning", () =>
        {
            const int origin = 6 * 3600 - 700;
            var world = Tower(10);
            var t = new TransportSystem(world, clockOriginSeconds: origin);
            Pass(t.InstallBank(express.Definition(1, x, 0, 10, 1, [5], carsPerShaft: 2)));
            Pass(t.ConfigureCar(1, 1, [0, 5], 0, serviceSchedule: officeHours));
            Pass(t.RequestJourney(1, 0, x, 10, x));
            Advance(t, 200);
            var moving = t.Cars[1];
            Check(t.Cars[0].ScheduledOff && moving is { PassengerCount: 1, State: CarState.Traveling },
                "Expected one Off source and one occupied recipient.");
            Pass(t.CopyCarSettings(1, 1));
            Check(SameMotion(moving, t.Cars[1]) && t.Cars.All(c => c.ScheduledOff) && !t.CanReach(0, x, 5, x),
                "A copied closure dropped an accepted ride or still accepted calls.");
            Pass(t.RequestJourney(2, 0, x, 5, x));
            t = Reload(world, t, origin);
            Advance(t, 559);
            Check(t.JourneyFor(1)?.State == JourneyState.Riding, "An Off car evacuated its riders early.");
            Advance(t, 650);
            Check(t.JourneyFor(1)?.State == JourneyState.Arrived && t.JourneyFor(2)?.State == JourneyState.Unreachable
                && t.Cars[1] is { ScheduledOff: true, Floor: 10, Returning: false, Positioning: false }
                && !t.Drives().Any(), "An Off car repositioned, drew idle power or accepted a new rider.");
            t = Reload(world, t, origin);
            Advance(t, 699);
            Check(t.Cars[1].Floor == 10 && t.Cars[1].ScheduledOff, "Reopening an Off save started an early return.");
            Advance(t, 730);
            Check(t.Cars[1] is { ScheduledOff: false, Positioning: true, TargetFloor: 5 } && t.Drives().Count() == 2,
                "The next On period did not reactivate the saved route and power feeds.");
            Advance(t, 1100);
            Check(t.JourneyFor(2)?.State == JourneyState.Arrived && t.Cars.All(c => !c.Changing && c.Floor == 0),
                "Reopening did not restore service and standby.");
        }));

        cases.Add(("Copy settings: all-day On never overrides manual suspension or a real power cut", () =>
        {
            var world = Tower(5);
            var t = new TransportSystem(world);
            Pass(t.InstallBank(local.Definition(1, x, 0, 5, 1, [], carsPerShaft: 3)));
            int second = Id(t, 2), third = Id(t, 3);
            Pass(t.SetCarOutOfService(1, second, true));
            t.ApplyPower(t.Drives().Where(d => d.Car == third).ToHashSet());
            foreach (var recipient in t.Cars.Skip(1))
                Pass(t.ConfigureCar(1, recipient.CarId, recipient.Stops, null, serviceSchedule: officeHours));
            Pass(t.CopyCarSettings(1, 1, ["service"]));
            Check(t.Cars.All(c => !c.ScheduledOff && c.ServiceSchedule == null) &&
                t.Cars[1].Suspended && t.Cars[2].PowerLost && t.Banks.Single().AvailableCarCount == 1,
                "Copying On restored an unavailable drive.");
        }));

        cases.Add(("Copy settings: two busy banks preserve queue ages and arrivals with four workers", () =>
        {
            var world = Tower(10);
            var serial = new TransportSystem(world);
            Pass(serial.InstallBank(express.Definition(1, x, 0, 10, 2, [], carsPerShaft: 8)));
            Pass(serial.InstallBank(express.Definition(2, 40, 0, 10, 1, [], carsPerShaft: 8)));
            Advance(serial, 7);
            for (int id = 1; id <= 792; id++)
            {
                int bay = id <= 528 ? x : 40;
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
                Check(Save(serial) == Save(parallel), $"Worker dispatch diverged at {tick}.");
            }

            CompareAt(25);
            Check(serial.Metrics is { Riding: 768, Waiting: 24 }, "Expected full cars plus one overflow rider per car.");
            foreach (var run in new[] { serial, parallel })
            {
                int source = Id(run, 6);
                var routes = new StopSchedule([0, 10], [0, 5, 10], [0, 10], [0, 5]);
                Pass(run.ConfigureCar(1, source, routes.Night, null, stopSchedule: routes));
                Pass(run.CopyCarSettings(1, source));
            }
            CompareAt(55);
            var waiting = serial.Journeys.Where(j => j.State == JourneyState.Waiting).ToArray();
            Check(waiting.Length == 24 && waiting.All(j => j.WaitSinceTick == 7) &&
                waiting.Where(j => j.BankId == 1).All(j => serial.Cars.Any(c => c.BankId == 1 &&
                    c.ShaftId == 2 && c.CarId == j.CarId)), "A replacement call lost its age or chose a draining shaft.");
            CompareAt(390);
            CompareAt(800);
            CompareAt(1300);
            Check(first.Count == 792 && first.Select(r => r.Id).Distinct().Count() == 792 && first.SequenceEqual(second) &&
                serial.Metrics is { WaitSampleCount: 792, AbandonedTrips: 0 }, "Arrival times, queue ages or ownership differed.");
        }));
    }

    private static int Id(TransportSystem t, int slot, int shaft = 1) =>
        t.Cars.Single(c => c.BankId == 1 && c.ShaftId == shaft && c.Slot == slot).CarId;

    private static bool Same(StopSchedule? a, StopSchedule b) =>
        a != null && Enum.GetValues<StandbyPeriod>().All(period => a.For(period).SequenceEqual(b.For(period)));

    private static bool SameMotion(CarView a, CarView b) =>
        a.CarId == b.CarId && a.X == b.X && a.Capacity == b.Capacity && a.Floor == b.Floor &&
        a.DrawFloor == b.DrawFloor && a.TargetFloor == b.TargetFloor && a.State == b.State &&
        a.RemainingTicks == b.RemainingTicks && a.PassengerIds.SequenceEqual(b.PassengerIds);

    private static void Advance(TransportSystem t, int tick)
    {
        while (t.CurrentTick < tick) t.Step(t.CurrentTick + 1);
    }
    private static string Save(TransportSystem t) => JsonSerializer.Serialize(t.CaptureSnapshot());

    private static TransportSystem Reload(ConstructionWorld world, TransportSystem t, int origin = 0) =>
        TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!,
            clockOriginSeconds: origin);
    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string detail) { if (!success) throw new Exception(detail); }
}
