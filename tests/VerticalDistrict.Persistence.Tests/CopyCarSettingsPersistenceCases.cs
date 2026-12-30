using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class CopyCarSettingsPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Copy settings: two eight-car shafts retain independent routes, vacancies and manual suspensions", ShaftScope),
        ("Copy settings: legacy partial copies validate every recipient and retain untouched groups", LegacyBanks),
        ("Copy settings: a fixed handoff preserves real riders across manual and automatic saves", () => AcceptedRide(false)),
        ("Copy settings: timed Off finishes an accepted ride before parking", () => AcceptedRide(true)),
        ("Copy settings: closures, power cuts and midnight billing follow the session clock", ClockAndPower),
        ("Copy settings: corrupted schedules and orphaned handoffs are rejected", InvalidRecords)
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
        Check(copy.Serialize() == saved, $"Reload changed car or tower state at {g.ClockText}.");
        return copy;
    }

    private static CarView Slot(GameSession g, int slot) => g.Transport.Cars.Single(c => c.ShaftId == 1 && c.Slot == slot);
    private static JsonObject FirstCar(string json) => JsonNode.Parse(json)!["transport"]!["banks"]![0]!["car"]!.AsObject();
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }

    private void ShaftScope()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 2, [], 8)));
        int source = Slot(g, 6).CarId;
        Good(g.RemoveManagedCar(1, Slot(g, 4).CarId));
        Good(g.SetManagedCarEnabled(1, source, false));
        var plan = new StopSchedule([0, 3, 10], [0, 4, 5, 6, 10], [0, 7, 10], [0, 10]);
        var home = new StandbySchedule(3, 5, 7, null);
        var service = new ServiceSchedule(false, true, true, false);
        Good(g.ConfigureCar(1, source, plan.Morning, null, home, plan, serviceSchedule: service));
        int entries = g.World.Ledger.Count;
        long balance = g.World.CashMinor;
        var old = g.InspectLargeBank(1)!;
        Good(g.CopyCarSettings(1, source));
        g = Replay(g);
        var current = g.InspectLargeBank(1)!;
        Check(g.World.Ledger.Count == entries && g.World.CashMinor == balance && current.Lanes == 2 &&
            current.Seats == old.Seats && current.DailyUpkeepMinor == old.DailyUpkeepMinor &&
            current.Cars.Count == 15 && !current.Cars.Any(c => c.ShaftId == 1 && c.Slot == 4),
            "The copy billed construction, changed capacity or replaced a missing car.");
        foreach (var c in current.Cars)
        {
            if (c.ShaftId == 1)
                Check(c.StopSchedule!.Lunch.SequenceEqual(plan.Lunch) && c.Stops.SequenceEqual(plan.Morning)
                    && c.StandbySchedule == home && c.ServiceSchedule == service && c.ScheduledOff
                    && c.Suspended == (c.CarId == source), "A copied car lost a period or inherited manual suspension.");
            else Check(c.StopSchedule == null && c.ServiceSchedule == null && c.StandbySchedule == null
                && c.Stops.Length == 11 && !c.ScheduledOff, "An adjacent shaft was edited.");
        }
        var frozen = g.Serialize();
        var edit = g.ForkForSimulation();
        Good(edit.ConfigureCar(1, source, [0, 10], null, allDayStops: true, allDayService: true));
        Good(edit.ConfigureCar(1, Slot(edit, 2).CarId, plan.Morning, null, home, plan with { Night = [0, 4] }));
        edit = Replay(edit);
        Check(g.Serialize() == frozen && Slot(edit, 6).StopSchedule == null && Slot(edit, 6).Suspended &&
            Slot(edit, 2).StopSchedule!.Night.SequenceEqual([0, 4]) && Slot(edit, 1).StopSchedule!.Night.SequenceEqual([0, 10])
            && Slot(edit, 2).ServiceSchedule == service, "A later edit leaked into the source, another recipient or the saved tower.");
    }

    private void LegacyBanks()
    {
        foreach (string type in new[] { "local", "service", "express", "deluxe" })
        {
            var g = Tower();
            Good(g.Transport.InstallBank(new(1, 10, 0, 10, [0, 5, 10], ServiceOnly: type == "service", TypeId: type)));
            Check(!g.CopyCarSettings(1, 1).Success, "One car copied its settings to itself.");
            Good(g.AddManagedCar(1, 1));
            Good(g.AddManagedCar(1, 1));
            Good(g.ConfigureCar(1, 1, [0, 5, 10], 5));
            Good(g.ConfigureCar(1, Slot(g, 2).CarId, [0, 3, 5, 10], 0));
            var routes = new StopSchedule([0, 5, 10], [0, 5], [0, 5], [0, 3]);
            var off = new ServiceSchedule(true, true, true, false);
            Good(g.ConfigureCar(1, Slot(g, 3).CarId, routes.Morning, null, new(0, 0, 0, 3), routes, serviceSchedule: off));
            g = Replay(g);
            string before = g.Serialize();
            foreach (string[] bad in new string[][] { [], ["service", "service"], ["bad"], ["stops"], ["standby"] })
                Check(!g.CopyCarSettings(1, 1, bad).Success && g.Serialize() == before,
                    "A failed partial copy changed an earlier recipient or ignored an Off-period conflict.");
            Good(g.CopyCarSettings(1, 1, ["stops", "standby"]));
            g = Replay(g);
            Check(Slot(g, 3).ServiceSchedule == off && g.Transport.Cars.All(c => c.StopSchedule == null &&
                c.Stops.SequenceEqual([0, 5, 10]) && c.StandbyFloor == 5), "Copying both floor groups changed service hours.");
            Good(g.CopyCarSettings(1, 1, ["service"]));
            g = Replay(g);
            Check(g.Transport.Cars.All(c => c.ServiceSchedule == null && !c.ScheduledOff)
                && g.CaptureSnapshot().Transport.SchemaVersion == 4, "An all-day copy retained scheduled closures.");
        }
    }

    private void AcceptedRide(bool timed)
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 10, 0, 10, 1, [5], 2)));
        Good(g.BuildRoom("utility-room", 6, 0));
        Good(g.BuildRoom("office", 22, 10));
        int source = Slot(g, 2).CarId;
        int[] next = [0, 1, 2, 5];
        if (timed)
            Good(g.ConfigureCar(1, source, next, null, null, new(next, [0, 10], [0, 6, 7], [0, 5]),
                serviceSchedule: new(false, true, true, false)));
        else
        {
            Good(g.ConfigureCar(1, source, next, null));
            Good(g.SetManagedCarEnabled(1, source, false));
        }
        for (int t = 0; t < 7200 && Slot(g, 1) is not { State: CarState.Traveling, PassengerCount: > 0 }; t++) g.Step();
        var moving = Slot(g, 1);
        Check(moving is { State: CarState.Traveling, Floor: 0, TargetFloor: 5, PassengerCount: > 0 }
            && g.Transport.NextPassengerStop(1, moving.CarId) == (10, true), "No office ride departed for F10 via F5.");
        Good(g.CopyCarSettings(1, source));
        var copied = Slot(g, 1);
        Check(copied.Changing && copied.Stops.SequenceEqual(next) && copied.RunningStops.SequenceEqual([0, 5, 10])
            && copied.PassengerIds.SequenceEqual(moving.PassengerIds) && copied.DrawFloor == moving.DrawFloor
            && copied.RemainingTicks == moving.RemainingTicks && copied.ScheduledOff == timed && !copied.Suspended,
            "Copying settings interrupted an occupied ride or copied a manual suspension.");
        string saved = g.Serialize();
        Check(g.CaptureSnapshot().Transport.SchemaVersion == 6 &&
            FirstCar(saved).ContainsKey("pendingStops") == !timed && FirstCar(saved).ContainsKey("stopSchedule") == timed,
            "The handoff lost its version or route mode.");
        if (!timed)
        {
            Reject(saved, "missing pending route", c => c.Remove("pendingStops"));
            Reject(saved, "invalid pending stops", c => c["pendingStops"] = new JsonArray(0, 11));
        }

        var root = Directory.CreateTempSubdirectory("vd-car-copy-");
        try
        {
            SaveLibrary Open() => new(Path.Combine(root.FullName, "vd_saves"), root.FullName, catalog, rules, locations);
            string tower = Guid.NewGuid().ToString("N");
            var manual = Open().NewManual(g.CaptureSnapshot(), tower, 1, "In service");
            var auto = Open().Auto(g.CaptureSnapshot(), tower, 1);
            var restored = Open().Load(auto).Game;
            Check(Open().Load(manual).Game.Serialize() == saved && restored.Serialize() == saved, "A portable save dropped the handoff.");
            g.Advance(moving.RemainingTicks);
            restored.Advance(moving.RemainingTicks);
            var passing = Slot(g, 1);
            Check(g.Serialize() == restored.Serialize()
                && passing is { Changing: true, State: CarState.Traveling, Floor: 5, TargetFloor: 10 }
                && passing.RemainingTicks == 5 * rules.Transport.DefaultTravelTicksPerFloor
                && passing.PassengerIds.SequenceEqual(moving.PassengerIds)
                && g.Transport.NextPassengerStop(1, passing.CarId) == (10, true),
                "The pending route interrupted the accepted ride at F5 or opened unused doors.");
            int remaining = passing.RemainingTicks + rules.Transport.DefaultDoorTicks + 1; // Open and unload.
            g.Advance(remaining);
            restored.Advance(remaining);
            Check(g.Serialize() == restored.Serialize() && Slot(g, 1) is { Floor: 10, PassengerCount: 0 }
                && moving.PassengerIds.All(id => g.Transport.JourneyFor(id)?.Floor == 10),
                "An accepted rider missed the original landing time.");
            g = Replay(g);
            g.Advance(150);
            if (timed)
                Check(Slot(g, 1) is { ScheduledOff: true, Floor: 10, Changing: true }, "An Off car repositioned before opening.");
            else Check(Slot(g, 1) is { Changing: false, Floor: 5, StopSchedule: null }
                && Slot(g, 1).RunningStops.SequenceEqual(next) && !FirstCar(g.Serialize()).ContainsKey("pendingStops"),
                "The empty car failed to activate the fixed route.");
            Replay(g);
        }
        finally { root.Delete(recursive: true); }
    }

    private void ClockAndPower()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [], 3)));
        Good(g.SetManagedCarEnabled(1, Slot(g, 3).CarId, false));
        Good(g.ConfigureCar(1, 1, Slot(g, 1).Stops, null, serviceSchedule: new(true, false, true, false)));
        Good(g.CopyCarSettings(1, 1, ["service"]));
        g.Advance(11 * 3600 - g.ClockOriginSeconds);
        g = Replay(g);
        Check(g.Transport.Cars.All(c => c.ScheduledOff) && g.InspectLargeBank(1)!.EnabledPower == 0,
            "The copied lunch closure failed to suspend the shaft.");
        Good(g.SetUtilitySupply("Grid", false));
        g.Advance(4 * 3600 + 61);
        g = Replay(g);
        Check(g.Transport.Cars.All(c => !c.ScheduledOff && c.IsOutOfService) && Slot(g, 1).PowerLost && Slot(g, 3).Suspended,
            "Scheduled opening overrode manual suspension or a real outage.");
        Good(g.SetUtilitySupply("Grid", true));
        g.Advance(61);
        Check(g.InspectLargeBank(1)!.EnabledPower == 48, "Power did not recover for the two active cars.");
        g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick)));
        g = Replay(g);
        Check(g.Transport.Cars.All(c => c.ScheduledOff) && g.World.Ledger.Count(e => e.Category == "Operations.ElevatorUpkeep") == 3,
            "Midnight reopened the shaft or stopped upkeep for installed cars.");
        g.Advance(6 * 3600);
        Check(Replay(g).Transport.Cars.All(c => !c.ScheduledOff) && Slot(g, 3).Suspended, "Morning service failed to resume correctly.");
    }

    private void InvalidRecords()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [], 2)));
        Good(g.ConfigureCar(1, 1, Slot(g, 1).Stops, null, serviceSchedule: new(false, true, false, true)));
        Good(g.CopyCarSettings(1, 1));
        string saved = g.Serialize();
        Check(!saved.Contains("scheduledOff") && Slot(Replay(g), 2).ScheduledOff, "The active state was not derived from the clock.");
        foreach (string key in new[] { "morning", "lunch", "evening", "night" })
            Reject(saved, "missing " + key, c => c["serviceSchedule"]!.AsObject().Remove(key));
        Reject(saved, "extra period", c => c["serviceSchedule"]!["midnight"] = true);
        Reject(saved, "explicit null", c => c["serviceSchedule"] = null);
        Reject(saved, "numeric switch", c => c["serviceSchedule"]!["lunch"] = 1);
        Reject(saved, "text switch", c => c["serviceSchedule"]!["night"] = "Off");
        Reject(saved, "unsupported old version", c => c.Root["transport"]!["schemaVersion"] = 5);
        Reject(saved, "pending stops without handoff", c => c["pendingStops"] = new JsonArray(0, 5));
        Check(g.Serialize() == saved, "Malformed candidates changed the original session.");
    }

    private void Reject(string saved, string issue, Action<JsonObject> change)
    {
        var car = FirstCar(saved);
        change(car);
        try { GameSession.Deserialize(catalog, rules, locations, car.Root.ToJsonString()); }
        catch (SaveValidationException) { return; }
        throw new InvalidOperationException($"Accepted invalid copy state: {issue}.");
    }
}
