using VerticalDistrict.Core.Simulation;
using static VerticalDistrict.Core.Simulation.UtilitySolver;

internal static class UtilitySolverCases
{
    internal static void Register(List<(string Name, Action Test)> cases)
    {
        cases.Add(("Utilities: emergency dispatch, limited battery, recharge and fuel", Backup));
        cases.Add(("Utilities: site contract, blackout, solar and disconnected plant", Power));
        cases.Add(("Utilities: distinguish pressure, dry riser, broken branch and chained pumps", Pressure));
        cases.Add(("Utilities: potable storage, greywater, rain and leak metering", Water));
        cases.Add(("Utilities: independent air, thermal storage, exclusive heat pumps and controls", Climate));
        cases.Add(("Utilities: cabinets, wired capacity, radio failover and cooled servers", Data));
        cases.Add(("Utilities: waste mass, compaction, delayed generation and no black start", Waste));
        cases.Add(("Utilities: chute backpressure, blocked branches and pneumatic limits", Collection));
        cases.Add(("Utilities: location-specific sunshine, rain and forecast replay", Weather));
    }

    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    private static void Equal(double expected, double observed)
        => Check(Math.Abs(expected - observed) < 1e-7, $"Expected {expected}, received {observed}");

    private static UtilityDevice Unit(long id, string kind, int floor = 0, double stored = 0)
        => new(id, kind, floor, new(stored));

    private static UtilityZone Resume(UtilityZone zone, UtilityResult result) => zone with
    {
        Devices = zone.Devices.Select(m => m with { Inventory = result.Inventories[m.Id] }).ToArray(),
        Consumers = zone.Consumers.Select(r => r with { Inventory = result.Inventories[r.Id] }).ToArray()
    };

    private static void Backup()
    {
        var zone = new UtilityZone([Unit(1, "battery-bank", stored: 120)], [new(2, 0, new(), Power: 60)], Grid: false);
        var forecast = Solve(zone, 0);
        Equal(120, forecast.Inventories[1].Stored);
        Equal(40, forecast.Consumers[2].Power.Delivered);
        Equal(20, forecast.Shortfall);
        for (int h = 0; h < 3; h++)
        {
            var step = Solve(zone, 1);
            Equal(40, step.Devices[1].Load);
            Equal(20, step.Shortfall);
            Equal(0, step.Imported);
            zone = Resume(zone, step);
        }
        Equal(60, Solve(zone, 0).Shortfall);
        var restored = Solve(zone with { Grid = true, Power = 80 }, 1);
        Equal(18, restored.Inventories[1].Stored);
        Equal(80, restored.Imported);
        var generator = Solve(zone with { Devices = [Unit(1, "standby-generator", stored: 32)], CriticalPower = 4 }, 1);
        Equal(0, generator.Inventories[1].Stored);
        Equal(28, generator.Consumers[2].Power.Delivered);
    }

    private static void Power()
    {
        var zone = new UtilityZone([Unit(1, "high-voltage-substation")], [new(3, 0, new(), Power: 500)], GridLimit: 200);
        Equal(200, Solve(zone, 1).Imported);
        Equal(500, Solve(zone with { Grid = false }, .5).Shortfall);
        zone = zone with { Devices = [Unit(1, "rooftop-solar-array")], Grid = false, Daylight = .5 };
        Equal(45, Solve(zone, 1).Consumers[3].Power.Delivered);
        Equal(0, Solve(zone with { Devices = [zone.Devices[0] with { Offline = "Roof covered" }] }, 1).Draw);
    }

    private static void Pressure()
    {
        var zone = new UtilityZone([], [new(5, 36, new(), Water: 12)], Power: 10, Water: 12);
        Check(Solve(zone, 1).Consumers[5].Water.Reason == "Pressure ends on 24F", "Missing pressure diagnosis");
        zone = zone with { Devices = [Unit(1, "pressure-booster", 21)] };
        var flow = Solve(zone, 1);
        Equal(36, flow.Pressure);
        Equal(12, flow.Consumers[5].Water.Delivered);
        Equal(5, flow.Draw);
        var dry = Solve(zone with { Water = 0 }, 1);
        Check(dry.Devices[1].Status == "Dry inlet" && dry.Consumers[5].Water.Reason == "Source exhausted", "Dry inlet");
        Check(Solve(zone with { WaterConnected = false }, 1).Consumers[5].Water.Reason == "Disconnected branch", "Disconnected riser");
        zone = zone with
        {
            Devices = [Unit(1, "pressure-booster", 21), Unit(2, "pressure-booster", 36)],
            Consumers = [new(5, 51, new(), Water: 12), new(6, 0, new(), Water: 4)]
        };
        var chain = Solve(zone, .5);
        Equal(12, chain.Consumers[5].Water.Delivered);
        Equal(0, chain.Consumers[6].Water.Delivered);
        Equal(5, chain.Imported);
        Equal(0, Solve(zone with { Devices = [zone.Devices[1]] }, 1).Consumers[5].Water.Delivered);
    }

    private static void Water()
    {
        var zone = new UtilityZone([Unit(1, "greywater-recycler")], [new(5, 1, new(), Water: 6, Reuse: 8, Wash: 6)],
            Power: 100, Water: 6);
        var reuse = Solve(zone, 1);
        Equal(4.5, reuse.Devices[1].Load);
        Equal(10.5, reuse.Consumers[5].Water.Delivered);
        zone = zone with { Devices = [zone.Devices[0], Unit(2, "rainwater-collector"), Unit(3, "reserve-water-tank")],
            Rain = 1, Water = 12 };
        var step = Solve(zone, 1);
        Equal(14, step.Consumers[5].Water.Delivered);
        Equal(5.5, step.Inventories[3].Stored);
        var shortage = Solve(Resume(zone, step) with { Water = 2, Rain = 0 }, 1);
        Equal(0, shortage.Inventories[3].Stored);
        Equal(12, shortage.Consumers[5].Water.Delivered);
        var leak = Solve(zone with { Devices = [Unit(1, "leak-detection-station"), Unit(2, "leak-detection-station")],
            Consumers = [new(5, 0, new(), Leak: 5)] }, 1);
        Equal(2, leak.Consumers[5].Leak);
        Equal(1, leak.Devices[1].Load + leak.Devices[2].Load);
    }

    private static void Climate()
    {
        var zone = new UtilityZone([Unit(1, "thermal-storage", stored: 360)], [new(5, 4, new(), Cooling: 90)], Power: 3);
        Equal(360, Solve(zone with { Grid = false }, 1).Inventories[1].Stored);
        for (int h = 0; h < 4; h++)
        {
            var state = Solve(zone, 1);
            Equal(90, state.Consumers[5].Cooling.Delivered);
            Equal(3, state.Imported);
            zone = Resume(zone, state);
        }
        Equal(0, Solve(zone, 1).Consumers[5].Cooling.Delivered);
        var load = Solve(zone with { Power = 100, Devices = [Unit(1, "chiller-plant"), Unit(2, "thermal-storage")] }, 1);
        Equal(81, load.Inventories[2].Stored);
        var split = Solve(new([Unit(1, "heat-pump-room"), Unit(2, "building-control-room"), Unit(3, "building-control-room")],
            [new(5, 1, new(), Cooling: 90, Heating: 80, Air: 5)], Power: 100, Fibre: 2), 1);
        Equal(90, split.Consumers[5].Cooling.Delivered);
        Equal(0, split.Consumers[5].Heating.Delivered);
        Equal(0, split.Consumers[5].Air.Delivered);
        Equal(2.4, split.Saved);
        Equal(37.6, split.Draw);
    }

    private static void Data()
    {
        var zone = new UtilityZone([Unit(1, "floor-network-cabinet", 7), Unit(2, "backup-server-room")],
            [new(5, 7, new(), Endpoints: 80, Data: 1)], Power: 100, Wired: false, Apps: false, Cooling: 18);
        var offline = Solve(zone, 1);
        Equal(0, offline.Consumers[5].Data.Delivered);
        Equal(80, offline.Consumers[5].Apps.Delivered);
        Equal(0, Solve(zone with { Cooling = 0 }, 1).Consumers[5].Apps.Delivered);
        var radio = Solve(zone with { Devices = [..zone.Devices, Unit(3, "rooftop-radio-relay")] }, 1);
        Equal(1, radio.Consumers[5].Data.Delivered);
        var cut = Solve(zone with { Devices = [Unit(3, "rooftop-radio-relay")] }, 1);
        Equal(0, cut.Consumers[5].Data.Delivered);
        var wired = zone with { Devices = [..zone.Devices, Unit(3, "fibre-exchange")], Wired = true, FibreLimit = .5 };
        Equal(.5, Solve(wired, 1).Consumers[5].Data.Delivered);
    }

    private static void Waste()
    {
        var zone = new UtilityZone([new(1, "trash-compactor", 0, new(Residual: 90))], [], Power: 100);
        var step = Solve(zone, 1);
        Equal(30, step.Inventories[1].WasteVolume);
        Equal(90, step.Inventories[1].WasteMass);
        Equal(0, Solve(Resume(zone, step), 1).Devices[1].Load);
        zone = new([Unit(1, "organic-digester")], [new(2, 3, new(), Organic: 80)], Power: 6);
        var processed = Solve(zone, 1);
        Equal(24, processed.Inventories[1].PendingEnergy);
        Equal(16, processed.Inventories[1].Residual);
        Equal(6, processed.Imported);
        var outage = zone with { Grid = false };
        Equal(0, Solve(outage, 1).Devices[1].Load);
        Equal(80, Solve(Resume(outage, processed), 1).Devices[1].Load);
    }

    private static void Collection()
    {
        var zone = new UtilityZone([Unit(1, "waste-chute-inlet", 2), new(2, "trash-compactor", 0, new(Compact: 540))],
            [new(5, 2, new(), Waste: 90)]);
        Equal(90, Solve(zone, 1).Inventories[5].Residual);
        var input = new UtilityZone([Unit(1, "waste-chute-inlet", 2), Unit(2, "pneumatic-waste-hub", -1)],
            zone.Consumers, Power: 28);
        var next = Solve(input, 1);
        Equal(60, next.Inventories[2].Residual);
        Equal(30, next.Inventories[5].Residual);
    }

    private static void Weather()
    {
        Equal(0, UtilityWeather.Sample("tokyo", "central", 0).Sun);
        Check(UtilityWeather.Sample("tokyo", "central", 43200).Sun > 0, "Missing local daylight");
        Check(UtilityWeather.Sample("civic-center", "central", 43200) == UtilityWeather.Sample("beijing", "central", 43200),
            "Tutorial climate differs from scenery");
        var rain = Enumerable.Range(0, 1440).Select(n => UtilityWeather.Sample("tokyo", "central", n * 1800L).Rain).ToArray();
        Check(rain.Max() > 0 && rain.Min() == 0, "Location has no rain cycle");
    }
}
