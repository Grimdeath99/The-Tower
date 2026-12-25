using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class MultiShaftCopyPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Multi-shaft copy: a short fourth shaft blocks 24 valid edits without changing the saved tower", AtomicBatch),
        ("Multi-shaft copy: hours alone cross heights and equipment while preserving original routes", HoursOnly),
        ("Multi-shaft copy: sparse recipients remain independent through midnight and an outage", Overnight),
        ("Multi-shaft copy: lunch handoffs preserve riders and queue ages across a threaded restart", BusyHandoff)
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
        Check(copy.Serialize() == saved, $"Reload changed the tower at {g.ClockText}.");
        return copy;
    }

    private static CarView Car(GameSession g, int bank, int shaft, int slot = 1) =>
        g.Transport.Cars.Single(c => c.BankId == bank && c.ShaftId == shaft && c.Slot == slot);
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }

    private void AtomicBatch()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 2, [], 8)));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(2, 18, 0, 10, 2, [], 8)));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(3, 26, 0, 9, 1, [], 8)));
        for (int slot = 1; slot <= 8; slot++)
        {
            var stops = new StopSchedule([0, slot, slot + 1], [0, slot], [0, 9], [0, slot == 8 ? 10 : slot]);
            Good(g.ConfigureCar(1, Car(g, 1, 1, slot).CarId, stops.Morning, null,
                new(slot, null, 9, null), stops, serviceSchedule: new(true, slot % 2 == 0, true, false)));
        }
        g = Replay(g);
        string before = g.Serialize();
        (int BankId, int ShaftId)[] selected = [(1, 2), (2, 1), (2, 2)];
        var blocked = g.Transport.PreviewCopyShaftsSettings(1, 1, [.. selected, (3, 1)]);
        Check(!blocked.Success && blocked.Reviews.Length == 4 &&
            blocked.Reviews.Single(r => !r.Preview.Success) is { BankId: 3, ShaftId: 1 } issue &&
            issue.Preview.Message.Contains("Car 8") && issue.Preview.Message.Contains("Night") &&
            issue.Preview.Message.Contains("F10"), $"Wrong conflict. {blocked.Message}");
        Check(!g.CopyShaftsSettings(1, 1, [.. selected, (3, 1)]).Success &&
            !g.CopyShaftsSettings(1, 1, [.. selected, (2, 1)]).Success &&
            !g.CopyShaftsSettings(1, 1, [.. selected, (1, 1)]).Success && g.Serialize() == before,
            "A rejected selection changed a saved route, approved landing or earlier bank.");
        var review = g.Transport.PreviewCopyShaftsSettings(1, 1, selected);
        Check(review.Success && review.RecipientCount == 24 && review.Reviews.All(r =>
            r.Preview.Coverage.Single(c => c.Period == StandbyPeriod.Lunch).Cars == 4) &&
            g.Serialize() == before, "The preview wrote state or counted the wrong cars.");
        long balance = g.World.CashMinor;
        int entries = g.World.Ledger.Count;
        Good(g.CopyShaftsSettings(1, 1, selected));
        g = Replay(g);
        Check(g.World.CashMinor == balance && g.World.Ledger.Count == entries && g.Transport.Cars.Count == 40 &&
            g.Transport.Cars.Where(c => c.BankId == 3).All(c => c.Stops.SequenceEqual([0, 9]) && c.ServiceSchedule == null),
            "The copy billed construction, changed the roster or touched an unchecked shaft.");
        foreach (var (bank, shaft) in selected)
        for (int slot = 1; slot <= 8; slot++)
        {
            var source = Car(g, 1, 1, slot);
            var recipient = Car(g, bank, shaft, slot);
            Check(recipient.Stops.SequenceEqual([0, slot, slot + 1]) && recipient.ServiceSchedule == source.ServiceSchedule &&
                recipient.StandbySchedule == source.StandbySchedule && Enum.GetValues<StandbyPeriod>().All(period =>
                    recipient.StopSchedule!.For(period).SequenceEqual(source.StopSchedule!.For(period))),
                $"Wrong settings in Bank {bank}, Shaft {shaft}, Car {slot}.");
        }
    }

    private void HoursOnly()
    {
        var g = Tower();
        Good(g.World.BuildFloor(-1));
        Good(g.World.BuildFloor(-2));
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [], 2)));
        Good(g.Transport.InstallBank(new(2, 16, -2, 0, [-2, -1, 0], TypeId: "deluxe")));
        Good(g.AddManagedCar(2, 1));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(3, 22, 0, 5, 1, [1, 2])));
        var hours = new ServiceSchedule(false, true, true, false);
        int template = Car(g, 1, 1, 2).CarId;
        Good(g.ConfigureCar(1, template, [0, 10], 10, serviceSchedule: hours));
        Good(g.ConfigureCar(2, 1, [-2, -1, 0], -1));
        Good(g.ConfigureCar(2, Car(g, 2, 1, 2).CarId, [-2, 0], 0));
        var timed = new StopSchedule([0, 1, 2], [0, 2], [0, 5], [0, 1]);
        Good(g.ConfigureCar(3, 1, timed.Morning, null, new(1, 2, null, 0), timed));
        g = Replay(g);
        (int, int)[] targets = [(2, 1), (3, 1)];
        string before = g.Serialize();
        Check(!g.CopyShaftsSettings(1, 1, targets, "one_to_all", template).Success && g.Serialize() == before,
            "A full copy silently adjusted incompatible shaft heights.");
        Good(g.CopyShaftsSettings(1, 1, targets, "one_to_all", template, ["service"]));
        g = Replay(g);
        Check(g.Transport.Cars.Where(c => c.BankId != 1).All(c => c.ScheduledOff && c.ServiceSchedule == hours) &&
            Car(g, 2, 1).StandbyFloor == -1 && Car(g, 2, 1).Stops.SequenceEqual([-2, -1, 0]) &&
            Car(g, 2, 1, 2).StandbyFloor == 0 && Car(g, 2, 1, 2).Stops.SequenceEqual([-2, 0]) &&
            Car(g, 3, 1).StandbySchedule == new StandbySchedule(1, 2, null, 0) &&
            Car(g, 3, 1).StopSchedule!.Evening.SequenceEqual([0, 5]), "Operating hours replaced a floor group.");
        Good(g.CopyShaftsSettings(1, 1, targets, "one_to_all", Car(g, 1, 1).CarId, ["service"]));
        g = Replay(g);
        Check(g.Transport.Cars.Where(c => c.BankId != 1).All(c => !c.ScheduledOff && c.ServiceSchedule == null) &&
            Car(g, 1, 1, 2).ScheduledOff, "Always-on did not clear closures independently of the source.");
    }

    private void Overnight()
    {
        var g = Tower();
        Good(g.BuildRoom("utility-room", 6, 0));
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 2, [], 2)));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(2, 18, 0, 10, 1, [], 2)));
        Good(g.RemoveManagedCar(1, Car(g, 1, 2).CarId));
        Good(g.SetManagedCarEnabled(2, Car(g, 2, 1, 2).CarId, false));
        var plan = new StopSchedule([0, 2, 3], [0, 5], [0, 6], [0, 8]);
        int source = Car(g, 1, 1, 2).CarId;
        Good(g.ConfigureCar(1, source, plan.Morning, null, new(2, 5, null, 8), plan,
            serviceSchedule: new(true, false, true, false)));
        Good(g.CopyShaftsSettings(1, 1, [(2, 1), (1, 2)], "one_to_all", source));
        g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick - 1)));
        g = Replay(g);
        g.Step();
        g = Replay(g);
        Check(g.Day == 2 && g.Hour == 0 && g.Transport.Cars.Count == 5 && Car(g, 1, 2, 2).ScheduledOff &&
            !Car(g, 1, 1).ScheduledOff && g.Transport.Cars.Count(c => c.ScheduledOff && c.StandbyFloor == 8 &&
                c.Stops.SequenceEqual(plan.Night)) == 4 && g.InspectLargeBank(2)!.EnabledPower == 0,
            "A vacant slot was filled or a copied Night closure was lost at midnight.");
        Good(g.ConfigureCar(1, source, plan.Night, null, null, plan with { Morning = [0, 9] }));
        Good(g.ConfigureCar(2, 1, plan.Night, null, null, plan with { Morning = [0, 7] }));
        Good(g.SetUtilitySupply("Grid", false));
        g.Advance(6 * 3600 + 1);
        g = Replay(g);
        Check(Car(g, 1, 1, 2).Stops.SequenceEqual([0, 9]) && Car(g, 1, 2, 2).Stops.SequenceEqual(plan.Morning) &&
            Car(g, 2, 1).Stops.SequenceEqual([0, 7]) && Car(g, 2, 1, 2).Stops.SequenceEqual(plan.Morning) &&
            Car(g, 2, 1) is { ScheduledOff: false, PowerLost: true } && Car(g, 2, 1, 2).Suspended,
            "Morning linked separate schedules or overrode a physical outage or manual suspension.");
        Good(g.SetUtilitySupply("Grid", true));
        g.Advance(61);
        g = Replay(g);
        Check(g.InspectLargeBank(2)!.EnabledPower == HighCapacityLift.ExpressLarge.Power &&
            Car(g, 2, 1, 2).Suspended, "Restoring power reactivated a manually suspended car.");
    }

    private void BusyHandoff()
    {
        var g = Tower();
        Good(g.BuildRoom("utility-room", 6, 0));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 42, 0, 10, 1, [])));
        Good(g.ConfigureCar(1, 1, [0, 10], 0));
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(2, 20, 0, 10, 2, [])));
        int[] next = [0, 1, 2, 5];
        Good(g.ConfigureCar(2, 1, next, null, serviceSchedule: new(true, false, true, true)));
        Good(g.ConfigureCar(2, 2, [0, 5], null));
        // Two 10:59 crowds walk 42 bays, fill the express and leave a queue through lunch.
        Good(g.BuildRoom("event-hall", 0, 10));
        Good(g.BuildRoom("event-hall", 24, 10));
        g.Advance(11 * 3600 - g.ClockOriginSeconds - 61 * 60);
        foreach (var hall in g.World.Rooms.Where(r => r.DefinitionId == "event-hall")) Good(g.ScheduleEvent(hall.Id));
        int halfReturn = 5 * rules.Transport.DefaultTravelTicksPerFloor / 2;
        g.Advance(61 * 60 - 1 - halfReturn);
        Good(g.ConfigureCar(2, 2, [0, 5], 5));
        g.Advance(halfReturn);
        var moving = Car(g, 1, 1);
        var waiting = g.Transport.Journeys.Where(j => j.State == JourneyState.Waiting).ToArray();
        Check(moving is { State: CarState.Traveling, TargetFloor: 10, PassengerCount: > 0 } &&
            waiting.Length > 0 && Car(g, 2, 2).Returning, "Expected riders, waiting callers and an empty returning car.");
        var parallel = Replay(g);
        Good(g.CopyShaftsSettings(2, 1, [(1, 1), (2, 2)]));
        Good(parallel.CopyShaftsSettings(2, 1, [(2, 2), (1, 1)]));
        Check(g.Serialize() == parallel.Serialize(), "Changing the selection order changed the saved handoffs.");
        parallel = Replay(parallel);
        using var pool = new TowerWorkerPool(4);
        using var lane = new SimulationLane(new FixedStepRunner(rules), pool);
        void Compare(int ticks)
        {
            g.Advance(ticks);
            parallel = lane.Advance(parallel, ticks / (double)rules.GameSecondsPerRealSecond);
            Check(SpinWait.SpinUntil(() =>
            {
                parallel = lane.Advance(parallel, 0);
                return !lane.Pending;
            }, TimeSpan.FromSeconds(10)) && lane.Failure == null && parallel.Serialize() == g.Serialize(),
                $"Threaded handoff diverged at {g.ClockText}. {lane.Failure}");
        }
        Compare(1);
        Check(Car(g, 1, 1) is { ScheduledOff: true, Changing: true } occupied && occupied.Stops.SequenceEqual(next) &&
            occupied.PassengerIds.SequenceEqual(moving.PassengerIds) && occupied.RemainingTicks == moving.RemainingTicks - 1 &&
            Car(g, 2, 2) is { ScheduledOff: true, Changing: true } && g.InspectLargeBank(1)!.EnabledPower > 0,
            "Lunch interrupted an accepted ride or the returning segment.");
        Compare(moving.RemainingTicks - 1 + rules.Transport.DefaultDoorTicks + 1); // Open and unload.
        g = Replay(g);
        Check(g.InspectLargeBank(1) is { EnabledPower: 0, Onboard: 0 } && Car(g, 1, 1).Floor == 10 &&
            moving.PassengerIds.All(id => g.Transport.JourneyFor(id)?.Floor == 10) &&
            waiting.All(w => g.Transport.JourneyFor(w.PersonId) is { State: JourneyState.Waiting } current &&
                current.WaitSinceTick == w.WaitSinceTick), "A rider, waiting caller or drive lost its state at unloading.");
    }
}
