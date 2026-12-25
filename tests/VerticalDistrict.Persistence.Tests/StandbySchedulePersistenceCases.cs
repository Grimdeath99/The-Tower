using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class StandbySchedulePersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Standby: fixed and scheduled cars share one shaft in older and high-capacity banks", MixedModes),
        ("Standby: tower origins, four daily switches and midnight survive session reload", TowerClock),
        ("Standby: eight-car session forks, batches and a reload preserve an in-flight return across lunch", MovingReturn),
        ("Standby: malformed or inconsistent per-car schedules fail without affecting the tower", InvalidSchedules)
    ];

    private GameSession Tower(string location = "tokyo", bool legacy = false, int cars = 2)
    {
        var g = new GameSession(catalog, rules, locations, location, sandbox: true);
        Good(g.BuildRoom("lobby", 0, 0));
        for (int floor = 1; floor <= 10; floor++) Good(g.World.BuildFloor(floor));
        if (legacy)
        {
            Good(g.Transport.InstallBank(new(1, 10, 0, 10, [0, 3, 6, 10]), rules.ElevatorCostMinor));
            Good(g.AddManagedCar(1, 1));
        }
        else Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [], cars)));
        return g;
    }

    private GameSession Read(string json) => GameSession.Deserialize(catalog, rules, locations, json);
    private static CarView Slot(GameSession g, int slot) => g.Transport.Cars.Single(c => c.Slot == slot);
    private static JsonObject FirstBank(string json) => JsonNode.Parse(json)!["transport"]!["banks"]![0]!.AsObject();
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }

    private void MixedModes()
    {
        foreach (bool legacy in new[] { true, false })
        {
            var g = Tower(legacy: legacy);
            int first = Slot(g, 1).CarId, second = Slot(g, 2).CarId;
            Good(g.ConfigureCar(1, first, [0, 3, 6, 10], 3));
            string old = g.Serialize();
            Check(!old.Contains("standbySchedule"), "An all-day save should omit the schedule field.");
            g = Read(old);
            Check(Slot(g, 1) is { StandbyFloor: 3, StandbySchedule: null }
                && Slot(g, 2) is { StandbyFloor: null, StandbySchedule: null }, "Legacy fixed or Hold mode changed.");
            var choices = new StandbySchedule(0, 6, 10, null);
            long cash = g.World.CashMinor;
            Good(g.Transport.PreviewCarConfiguration(1, second, [0, 3, 6, 10], null, choices));
            Check(g.Serialize() == old, "A preview changed the published save.");
            Good(g.ConfigureCar(1, second, [0, 3, 6, 10], null, choices));
            string mixed = g.Serialize();
            var bank = FirstBank(mixed);
            var car = bank["additionalCars"]![0]!;
            Check(!bank["car"]!.AsObject().ContainsKey("standbySchedule") && car["standbyFloor"]!.GetValue<int>() == 0
                && JsonNode.DeepEquals(car["standbySchedule"], new JsonObject
                    { ["morning"] = 0, ["lunch"] = 6, ["evening"] = 10, ["night"] = null }),
                "The saved record must contain exactly four choices, including explicit Hold.");
            g = Read(mixed);
            Check(g.Serialize() == mixed && Slot(g, 2).StandbySchedule == choices && Slot(g, 1).StandbyFloor == 3
                && Slot(g, 1).ShaftId == Slot(g, 2).ShaftId && g.World.CashMinor == cash, "Mixed modes did not round-trip.");
            Good(g.ConfigureCar(1, second, [0, 6, 10]));
            g = Read(g.Serialize());
            Check(Slot(g, 2).StandbySchedule == choices, "An unrelated stop edit dropped the saved schedule.");
            Good(g.ConfigureCar(1, second, [0, 3, 6, 10], null));
            Check(!g.Serialize().Contains("standbySchedule") && Slot(Read(g.Serialize()), 2).StandbyFloor == null,
                "Returning to fixed Hold retained the previous schedule.");
        }
    }

    private void TowerClock()
    {
        var a = new StandbySchedule(0, 3, 6, null);
        var b = new StandbySchedule(3, 6, 0, 10);
        foreach (var location in new[] { "tokyo", LocationCatalog.CivicCenterId })
        {
            var g = Tower(location);
            Good(g.ConfigureCar(1, Slot(g, 1).CarId, [0, 3, 6, 10], null, a));
            Good(g.ConfigureCar(1, Slot(g, 2).CarId, [0, 3, 6, 10], null, b));
            Good(g.SetManagedCarEnabled(1, Slot(g, 2).CarId, false));
            void Expect(string time, StandbyPeriod period)
            {
                Check(g.Transport.StandbyTime == time && g.Transport.ActiveStandbyPeriod == period
                    && g.Hour == int.Parse(time[..2]) && g.Minute == int.Parse(time[3..])
                    && Slot(g, 1).StandbyFloor == a.For(period) && Slot(g, 2).StandbyFloor == b.For(period)
                    && Slot(g, 2).Suspended, $"Wrong {location} standby choice at {time}, tick {g.Tick}.");
            }
            Expect(location == "tokyo" ? "07:55" : "06:00", StandbyPeriod.Morning);
            var previous = StandbyPeriod.Morning;
            foreach (var (hour, period) in new[] { (11, StandbyPeriod.Lunch), (15, StandbyPeriod.Evening),
                (21, StandbyPeriod.Night), (24, StandbyPeriod.Night), (30, StandbyPeriod.Morning) })
            {
                g.Advance(checked((int)(hour * 3600 - g.ClockOriginSeconds - g.Tick - 1)));
                g = Read(g.Serialize());
                Expect($"{(hour - 1) % 24:00}:59", previous);
                g.Step();
                Expect($"{hour % 24:00}:00", period);
                string saved = g.Serialize();
                if (period == StandbyPeriod.Night)
                    Check(!FirstBank(saved)["car"]!.AsObject().ContainsKey("standbyFloor"), "Hold persisted a stale destination.");
                g = Read(saved);
                Expect($"{hour % 24:00}:00", period);
                previous = period;
            }
        }
    }

    private void MovingReturn()
    {
        var g = Tower(cars: 8);
        // Put lunch halfway through the first three-floor standby segment.
        int halfSegment = 3 * rules.Transport.DefaultTravelTicksPerFloor / 2;
        g.Advance(11 * 3600 - g.ClockOriginSeconds - 1 - halfSegment);
        var choices = new StandbySchedule(6, null, 3, 10);
        int id = Slot(g, 1).CarId;
        Good(g.ConfigureCar(1, id, [0, 3, 6, 10], null, choices));
        Good(g.ConfigureCar(1, Slot(g, 8).CarId, [0, 3, 6, 10], null, new(0, 10, 6, 3)));
        g.Advance(halfSegment);
        string before = g.Serialize();
        var moving = Slot(g, 1);
        Check(g.Transport.StandbyTime == "10:59" && moving is { Returning: true, TargetFloor: 3, StandbyFloor: 6 },
            "The morning return did not begin at the expected landing.");
        var copy = Read(before);
        var batch = g.ForkForSimulation();
        var edit = g.ForkForSimulation();
        Good(edit.ConfigureCar(1, id, moving.Stops, null, choices with { Evening = 0 }));
        Check(g.Serialize() == before && copy.Serialize() == before && Slot(edit, 1).RemainingTicks == moving.RemainingTicks
            && Slot(edit, 1).StandbySchedule?.Evening == 0, "A future-only edit leaked across sessions or changed motion.");
        copy.Step();
        var crossing = Slot(copy, 1);
        Check(copy.Transport.StandbyTime == "11:00" && crossing is { Returning: true, TargetFloor: 3, StandbyFloor: null }
            && crossing.RemainingTicks == moving.RemainingTicks - 1 && Slot(copy, 8).StandbyFloor == 10,
            "Lunch interrupted the current segment or missed a car.");
        copy = Read(copy.Serialize());
        copy.Advance(299);
        batch.Advance(300);
        Check(g.Serialize() == before, "Stepping the private fork changed the paused tower.");
        for (int i = 0; i < 300; i++) g.Step();
        Check(Slot(g, 1) is { Floor: 3, Returning: false, StandbyFloor: null } && g.Transport.Cars.Count == 8
            && g.Serialize() == copy.Serialize() && g.Serialize() == batch.Serialize(),
            "Restore or batch stepping diverged across the switch to Hold.");
    }

    private void InvalidSchedules()
    {
        var g = Tower();
        var choices = new StandbySchedule(0, 6, 10, null);
        Good(g.ConfigureCar(1, Slot(g, 1).CarId, [0, 3, 6, 10], null, choices));
        Good(g.ConfigureCar(1, Slot(g, 2).CarId, [0, 3, 6, 10], null, choices with { Morning = null }));
        string saved = g.Serialize();
        void Reject(string reason, Action<JsonObject> change, bool second = false)
        {
            var bank = FirstBank(saved);
            var car = second ? bank["additionalCars"]![0]! : bank["car"]!;
            change(car.AsObject());
            try { Read(bank.Root.ToJsonString()); }
            catch (SaveValidationException) { return; }
            throw new InvalidOperationException($"Accepted invalid schedule: {reason}.");
        }
        foreach (string key in new[] { "morning", "lunch", "evening", "night" })
            Reject("missing " + key, c => c["standbySchedule"]!.AsObject().Remove(key));
        Reject("extra period", c => c["standbySchedule"]!["midnight"] = 0);
        Reject("null schedule", c => c["standbySchedule"] = null);
        Reject("list", c => c["standbySchedule"] = new JsonArray());
        Reject("string", c => c["standbySchedule"]!["night"] = "Hold");
        Reject("boolean", c => c["standbySchedule"]!["lunch"] = true);
        Reject("fraction", c => c["standbySchedule"]!["morning"] = 0.5);
        Reject("unserved future stop", c => c["standbySchedule"]!["evening"] = 4, second: true);
        Reject("wrong effective floor", c => c["standbyFloor"] = 3);
        Reject("missing effective floor", c => c.Remove("standbyFloor"));
        Reject("floor during Hold", c => c["standbyFloor"] = 0, second: true);
        Check(g.Serialize() == saved && Read(saved).Serialize() == saved, "A rejected save changed the good tower.");
    }
}
