using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class CopyShaftSettingsPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Copy shaft: eight cross-bank schedules apply atomically and retain destination equipment", EightCars),
        ("Copy shaft: sparse parallel rosters and single-car transfers stay independent", SparseRosters),
        ("Copy shaft: a saved pending route survives a lunch closure with passengers", LunchRide),
        ("Copy shaft: a stranded office queue survives closure, reload and resumption", SavedQueue),
        ("Copy shaft: basement stops and closures survive midnight and a legacy bank reload", Midnight)
    ];

    private GameSession Tower()
    {
        var g = new GameSession(catalog, rules, locations, sandbox: true);
        Good(g.BuildRoom("lobby", 0, 0));
        for (int f = 1; f <= 10; f++) Good(g.World.BuildFloor(f));
        return g;
    }

    private GameSession Replay(GameSession g)
    {
        string saved = g.Serialize();
        var copy = GameSession.Deserialize(catalog, rules, locations, saved);
        Check(copy.Serialize() == saved, $"Reload changed shaft or tower state at {g.ClockText}.");
        return copy;
    }

    private static CarView Car(GameSession g, int bank, int shaft, int slot = 1) =>
        g.Transport.Cars.Single(c => c.BankId == bank && c.ShaftId == shaft && c.Slot == slot);
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }

    private void EightCars()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [], 8)));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(2, 20, 0, 9, 1, [], 8)));
        void SetSource(int slot, int night)
        {
            var stops = new StopSchedule([0, slot, slot + 1], [0, slot], [0, 9], [0, night]);
            Good(g.ConfigureCar(1, Car(g, 1, 1, slot).CarId, stops.Morning, null,
                new(slot, null, 9, night), stops, serviceSchedule: new(true, slot % 2 == 0, true, false)));
        }
        for (int slot = 1; slot <= 8; slot++) SetSource(slot, slot);
        Check(g.Transport.PreviewCopyShaftSettings(1, 1, 2, 1).Success, "Compatible adjacent express stops were rejected.");
        // Change just the last Off period after a valid review. A stale confirmation must not write cars 1–7.
        SetSource(8, 10);
        g = Replay(g);
        string saved = g.Serialize();
        var invalid = g.Transport.PreviewCopyShaftSettings(1, 1, 2, 1);
        var rejected = g.CopyShaftSettings(1, 1, 2, 1);
        Check(!invalid.Success && !rejected.Success && invalid.Message.Contains("Car 8") &&
            invalid.Message.Contains("Night") && invalid.Message.Contains("F10") && g.Serialize() == saved,
            $"An invalid Off period was not reported atomically. {invalid.Message}");

        SetSource(8, 8);
        long balance = g.World.CashMinor;
        int entries = g.World.Ledger.Count;
        var before = g.InspectLargeBank(2)!;
        Good(g.CopyShaftSettings(1, 1, 2, 1));
        g = Replay(g);
        var current = g.InspectLargeBank(2)!;
        Check(g.World.CashMinor == balance && g.World.Ledger.Count == entries && current.Cars.Count == 8 &&
            current.Seats == before.Seats && current.DailyUpkeepMinor == before.DailyUpkeepMinor,
            "The transfer bought cars, changed equipment or billed the tower.");
        for (int slot = 1; slot <= 8; slot++)
        {
            var west = Car(g, 1, 1, slot);
            var east = Car(g, 2, 1, slot);
            Check(east.X == 20 && east.Capacity == HighCapacityLift.ExpressLarge.Capacity &&
                east.Stops.SequenceEqual([0, slot, slot + 1]) && east.StandbyFloor == slot &&
                east.ServiceSchedule == west.ServiceSchedule && east.StandbySchedule == west.StandbySchedule &&
                Enum.GetValues<StandbyPeriod>().All(p => east.StopSchedule!.For(p).SequenceEqual(west.StopSchedule!.For(p))),
                $"A setting or equipment mismatch survived reload for Car {slot}.");
        }
        // The provisional grid can power the two first cars together, not all sixteen.
        foreach (var c in g.Transport.Cars.Where(c => c.Slot > 1))
            Good(g.SetManagedCarEnabled(c.BankId, c.CarId, false));
        g.Step();
        Check(Car(g, 1, 1) is { Returning: true, TargetFloor: 1 } local &&
            local.RemainingTicks == rules.Transport.DefaultTravelTicksPerFloor - 1 &&
            Car(g, 2, 1) is { Returning: true, TargetFloor: 1 } express &&
            express.RemainingTicks == rules.Transport.DefaultTravelTicksPerFloor - 1,
            $"Both cars should use standard elevator timing. {Car(g, 1, 1)} and {Car(g, 2, 1)}.");
        Replay(g);
    }

    private void SparseRosters()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 2, [], 8)));
        foreach (var c in g.Transport.Cars.Where(c => c.ShaftId == 1 ? c.Slot is not (1 or 3 or 6) : c.Slot is not (1 or 2 or 3 or 8)))
            Good(g.RemoveManagedCar(1, c.CarId));
        int template = Car(g, 1, 1, 6).CarId;
        Good(g.ConfigureCar(1, Car(g, 1, 1).CarId, [0, 3], 3));
        Good(g.ConfigureCar(1, Car(g, 1, 1, 3).CarId, [0, 4], null, serviceSchedule: new(true, false, false, true)));
        var plan = new StopSchedule([0, 1], [0, 2], [0, 3], [0, 4]);
        var hours = new ServiceSchedule(true, false, true, false);
        Good(g.ConfigureCar(1, template, plan.Morning, null, new(1, 2, null, 4), plan, serviceSchedule: hours));
        Good(g.SetManagedCarEnabled(1, Car(g, 1, 2, 8).CarId, false));
        g = Replay(g);
        var preview = g.Transport.PreviewCopyShaftSettings(1, 1, 1, 2);
        Check(preview.Success && preview.RecipientSlots.SequenceEqual([1, 3]) && preview.KeptSlots.SequenceEqual([2, 8]) &&
            preview.UnmatchedSlots.SequenceEqual([6]) && preview.Coverage.Single(c => c.Period == StandbyPeriod.Lunch).Cars == 2,
            "Match mode lost a slot, ignored kept coverage or counted a suspended car.");
        Good(g.CopyShaftSettings(1, 1, 1, 2));
        g = Replay(g);
        Check(Car(g, 1, 2).StandbyFloor == 3 && Car(g, 1, 2, 3).Stops.SequenceEqual([0, 4]) &&
            Car(g, 1, 2, 2).Stops.Length == 11 && Car(g, 1, 2, 8) is { Suspended: true, ServiceSchedule: null },
            "A matching copy compacted the destination roster.");
        string saved = g.Serialize();
        Check(!g.CopyShaftSettings(1, 1, 1, 2, "one_to_all", template, ["standby"]).Success && g.Serialize() == saved,
            "Incompatible partial preferences changed the tower.");
        Good(g.CopyShaftSettings(1, 1, 1, 2, "one_to_all", template));
        g = Replay(g);
        Check(g.Transport.Cars.Count == 7 && Car(g, 1, 2, 8).Suspended &&
            g.Transport.Cars.Where(c => c.ShaftId == 2).All(c => c.ServiceSchedule == hours && c.StopSchedule!.Night.SequenceEqual([0, 4])),
            "The unmatched source could not reach every destination or modified the installed fleet.");
        Good(g.ConfigureCar(1, template, [0, 10], null, allDayStops: true, allDayService: true));
        Good(g.ConfigureCar(1, Car(g, 1, 2, 2).CarId, plan.Morning, null, null, plan with { Night = [0, 10] }));
        g = Replay(g);
        Check(Car(g, 1, 1, 6).StopSchedule == null && Car(g, 1, 2, 2).StopSchedule!.Night.SequenceEqual([0, 10]) &&
            Car(g, 1, 2, 3).StopSchedule!.Night.SequenceEqual([0, 4]) && Car(g, 1, 2, 3).ServiceSchedule == hours,
            "A later edit leaked between shafts or across recipients.");
    }

    private void LunchRide()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 42, 0, 10, 1, [])));
        Good(g.ConfigureCar(1, 1, [0, 10], 0));
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(2, 20, 0, 10, 2, [])));
        Good(g.BuildRoom("utility-room", 6, 0));
        Good(g.BuildRoom("event-hall", 0, 10));
        int[] next = [0, 1, 2, 5];
        Good(g.ConfigureCar(2, 1, next, null, serviceSchedule: new(true, false, true, true)));
        Good(g.SetManagedCarEnabled(2, 2, false));
        int lunch = 11 * 3600 - g.ClockOriginSeconds;
        // The 10:59 crowd walks 42 bays, then boards a direct ride across the lunch boundary.
        g.Advance(lunch - 61 * 60);
        Good(g.ScheduleEvent(g.World.Rooms.Single(r => r.DefinitionId == "event-hall").Id));
        g.Advance(61 * 60 - 1);
        var moving = Car(g, 1, 1);
        Check(moving is { State: CarState.Traveling, TargetFloor: 10, PassengerCount: > 0 },
            $"No event riders aboard before lunch. {moving.State}, {moving.PassengerCount} riders.");
        Good(g.CopyShaftSettings(2, 1, 1, 1));
        g = Replay(g);
        // Use the car in transit as a template. Its saved route must win over the old physical trip.
        Good(g.CopyShaftSettings(1, 1, 2, 2));
        Check(Car(g, 2, 2).Suspended && Car(g, 2, 2).Stops.SequenceEqual(next),
            "A pending route was replaced with the in-flight car's old route.");
        g.Step();
        var after = Car(g, 1, 1);
        Check(after.ScheduledOff && after.Changing && after.RunningStops.SequenceEqual([0, 10]) &&
            after.Stops.SequenceEqual(next) && after.PassengerIds.SequenceEqual(moving.PassengerIds) &&
            after.RemainingTicks == moving.RemainingTicks - 1, "Lunch interrupted the accepted trip.");
        var restored = Replay(g);
        int untilUnload = after.RemainingTicks + rules.Transport.DefaultDoorTicks + 1;
        g.Advance(untilUnload);
        restored.Advance(untilUnload);
        Check(restored.Serialize() == g.Serialize() && Car(g, 1, 1) is { Floor: 10, PassengerCount: 0, ScheduledOff: true } &&
            moving.PassengerIds.All(id => g.Transport.JourneyFor(id)?.Floor == 10),
            "An accepted rider lost their original landing or arrival time after reload.");
        Replay(g);
    }

    private void SavedQueue()
    {
        var g = Tower();
        Good(g.Transport.InstallBank(new(1, 10, 0, 10, [0, 10], 4, 10, 10)));
        Good(g.Transport.InstallBank(new(2, 20, 0, 1, [0, 1])));
        Good(g.BuildRoom("utility-room", 6, 0));
        Good(g.BuildRoom("office", 22, 10));
        Good(g.ConfigureCar(2, 1, [0, 1], null, serviceSchedule: new(false, false, false, false)));
        JourneyView? queued = null;
        for (int i = 0; i < 7200 && queued == null; i++)
        {
            g.Step();
            queued = g.Transport.Journeys.FirstOrDefault(j => !j.Service && j.DestinationFloor == 10
                && j.State == JourneyState.Waiting && j.BankId == 1);
        }
        Check(queued != null, "Missing office queue.");
        long id = queued!.PersonId;
        Good(g.CopyShaftSettings(2, 1, 1, 1, fields: ["service"]));
        g.Advance(30);
        g = Replay(g);
        Check(g.Transport.JourneyFor(id) is { State: JourneyState.Waiting, CarId: null } held
            && held.WaitSinceTick == queued.WaitSinceTick, "An office commuter lost their place during closure.");
        Good(g.ConfigureCar(2, 1, [0, 1], null, allDayService: true));
        Good(g.CopyShaftSettings(2, 1, 1, 1, fields: ["service"]));
        g.Step();
        g = Replay(g);
        Check(g.Transport.JourneyFor(id) is { State: JourneyState.Waiting, CarId: 1 } resumed
            && resumed.WaitSinceTick == queued.WaitSinceTick, "A loaded hall call lost its original priority.");
        g.Advance(25);
        Check(Replay(g).Transport.JourneyFor(id)?.State == JourneyState.Riding, "A restored commuter did not board.");
    }

    private void Midnight()
    {
        var g = Tower();
        Good(g.World.BuildFloor(-1));
        Good(g.World.BuildFloor(-2));
        Good(g.Transport.InstallBank(new(1, 10, -2, 10, [-2, -1, 0, 1, 2, 10])));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(2, 20, -2, 10, 1, [0])));
        g = Replay(g);
        var routes = new StopSchedule([-2, -1, 0, 1], [0, 2], [0, 10], [-2, -1, 0]);
        Good(g.ConfigureCar(1, 1, routes.Morning, null, new(-1, 2, null, -2), routes,
            serviceSchedule: new(true, true, true, false)));
        Good(g.CopyShaftSettings(1, 1, 2, 1));
        g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick - 1)));
        g = Replay(g);
        g.Step();
        g = Replay(g);
        Check(g.Day == 2 && g.Hour == 0 && g.Transport.Cars.All(c => c.ScheduledOff && c.StandbyFloor == -2 &&
            c.Stops.SequenceEqual(routes.Night)), "Midnight erased a basement landing or resumed the Night closure.");
        var fork = g.ForkForSimulation();
        g.Advance(6 * 3600);
        fork.Advance(6 * 3600 - 1);
        fork.Step();
        Check(fork.Serialize() == g.Serialize() && Replay(g).Transport.Cars.All(c => !c.ScheduledOff &&
            c.StandbyFloor == -1 && c.Stops.SequenceEqual(routes.Morning)),
            "The morning handoff confused a signed basement stop with its positive counterpart.");
    }
}
