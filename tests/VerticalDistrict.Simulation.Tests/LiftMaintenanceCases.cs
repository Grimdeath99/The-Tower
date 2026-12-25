using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class LiftMaintenanceCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        GameSession NewTower()
        {
            var g = new GameSession(catalog, rules, locations);
            Pass(g.World.BuildFloor(1)); Pass(g.BuildRoom("lobby", 0, 0));
            Pass(g.Transport.InstallBank(new BankDefinition(1, 25, 0, 1, [0, 1], 8, 2, 1), rules.ElevatorCostMinor));
            return g;
        }

        static void UseLift(GameSession g, int trips)
        {
            for (int i = 0; i < trips; i++)
            {
                int from = g.Transport.Cars.First(c => !c.IsOutOfService).Floor, to = 1 - from;
                Pass(g.Transport.RequestJourney(9001, from, 25, to, 25, false, 1200));
                for (int t = 0; t < 120 && g.Transport.JourneyFor(9001)?.State != JourneyState.Arrived; t++) g.Step();
                Check(g.Transport.JourneyFor(9001)?.State == JourneyState.Arrived, "The sampled journey failed to arrive.");
                Pass(g.Transport.ForgetJourney(9001));
            }
        }

        cases.Add(("Lift maintenance accumulates partial travel across reloads, with one shared limit per bank and no idle credits", () =>
        {
            var g = NewTower();
            UseLift(g, 8);
            var partial = g.Transport.MaintenanceFor(1)!;
            Check(partial is { Wear: 0, WearUnits: 8, WindowUsed: 8, WindowStart: > 0 } &&
                !g.RequestLiftService(1).Success, "A new bank should not need service after just a few trips.");
            g = GameSession.Deserialize(catalog, rules, locations, g.Serialize());
            Check(g.Transport.MaintenanceFor(1) == partial, "Reload lost fractional travel or the bank's wear window.");
            Pass(g.Transport.AddCar(1, 2));
            Pass(g.Transport.SetCarOutOfService(1, 1, true));
            UseLift(g, 7);
            Check(g.Transport.MaintenanceFor(1) is { Wear: 0, WearUnits: 15 }, "Arrivals were rounded up or calculated per car.");
            UseLift(g, 1);
            var capped = g.Transport.MaintenanceFor(1)!;
            Check(capped is { Wear: 1, WearUnits: 0, WindowUsed: 16 } && capped.WindowStart == partial.WindowStart,
                "The second car did not contribute to the same bank.");
            g = GameSession.Deserialize(catalog, rules, locations, g.Serialize());
            UseLift(g, 32);
            Check(g.Transport.MaintenanceFor(1) == capped, "Heavy traffic exceeded the two-hour wear limit.");
            g.Advance(3 * LiftMaintenance.WindowTicks);
            Check(g.Transport.MaintenanceFor(1) == capped, "Idle time damaged equipment.");
            long resumed = g.Tick;
            UseLift(g, 32);
            Check(g.Transport.MaintenanceFor(1) is { Wear: 2, WearUnits: 0, WindowUsed: 16 } next && next.WindowStart > resumed,
                "The next trip did not start a fresh capped window.");
        }));

        cases.Add(("Lift maintenance: repeated rushes reach the first automatic order near day five", () =>
        {
            var g = NewTower();
            for (int window = 1; window <= LiftMaintenance.WarningWear; window++)
            {
                UseLift(g, 32);
                var state = g.Transport.MaintenanceFor(1)!;
                Check(state.Wear == window, $"Unexpected condition after traffic period {window}.");
                if (window == LiftMaintenance.WarningWear) break;
                Check(state.WorkRemaining == 0 && !state.WarnedAt.HasValue, "Automatic service started too early.");
                g.Advance(checked((int)(state.WindowStart + LiftMaintenance.WindowTicks - g.Tick)));
            }
            g.Advance(60);
            var order = g.Transport.MaintenanceFor(1)!;
            Check(order is { Wear: 60, WorkRemaining: LiftMaintenance.ServiceMinutes, Faulted: false }
                && order.WarnedAt >= 118 * 3600 && order.WarnedAt <= 121 * 3600,
                $"Expected a preventive order after roughly five days. Actual warning tick {order.WarnedAt}.");
            Check(g.World.Ledger.All(e => !e.Description.Contains("elevator parts")), "A waiting order charged for parts.");
        }));

        cases.Add(("Lift maintenance rejects invalid wear fractions, usage and window timestamps", () =>
        {
            var g = NewTower();
            UseLift(g, 1);
            var snapshot = g.Transport.CaptureSnapshot();
            var bank = snapshot.Banks[0];
            var valid = bank.LiftMaintenance!;
            foreach (var invalid in new[] { valid with { WearUnits = -1 }, valid with { WearUnits = LiftMaintenance.UnitsPerPoint },
                valid with { WindowUsed = LiftMaintenance.UnitsPerPoint + 1 }, valid with { WindowUsed = 0 },
                valid with { WindowStart = 0 }, valid with { WindowStart = g.Tick + 1 } })
            {
                snapshot.Banks[0] = bank with { LiftMaintenance = invalid };
                try { TransportSystem.RestoreSnapshot(g.World, snapshot, rules.Transport); }
                catch (ArgumentException e) when (e.Message.Contains("lift maintenance")) { continue; }
                throw new Exception($"Invalid wear state accepted: {invalid}");
            }
        }));

        cases.Add(("Lift maintenance warns before a fault, requires a reachable crew, and settles one repair after loading mid-work", () =>
        {
            var g = NewTower();
            // Start one trip short of each threshold rather than advancing many days.
            UseLift(g, 15);
            GameSession NearThreshold(GameSession source, int wear)
            {
                var save = JsonNode.Parse(source.Serialize())!;
                var recorded = save["transport"]!["banks"]![0]!["liftMaintenance"]!;
                recorded["wear"] = wear;
                recorded["windowUsed"] = 15;
                recorded["wearUnits"] = 15;
                return GameSession.Deserialize(catalog, rules, locations, save.ToJsonString());
            }
            g = NearThreshold(g, 59);
            UseLift(g, 1);
            g.Advance(60);
            Check(g.Transport.MaintenanceFor(1) is { Wear: 60, WorkRemaining: 10, Faulted: false },
                "Travel crossing 40% condition should open an order.");
            // Start the last trip with a fresh warning and no reachable crew.
            g = NearThreshold(g, 99);
            UseLift(g, 1);
            var state = g.Transport.MaintenanceFor(1)!;
            Check(state.Wear == 100 && state.WarnedAt.HasValue && !state.Faulted, "Equipment failed without a full warning window.");
            Check(g.Notices.Any(n => n.Text.Contains("needs preventive service")), "Missing early service warning.");
            g.Advance((int)(state.WarnedAt!.Value + 3600 - g.Tick));
            Check(g.Transport.MaintenanceFor(1)!.Faulted && g.Transport.Banks.Single().IsOutOfService, "The worn bank should be shut down.");
            Check(!g.Transport.SetBankOutOfService(1, false).Success, "Manual restore bypassed the fault.");
            var remote = g.BuildRoom("service-room", 0, 1); Pass(remote); Pass(g.SetStaff(remote.EntityId!.Value, 1));
            g.Advance(120);
            Check(g.Transport.MaintenanceFor(1)!.WorkRemaining == 30, "Unreachable staff repaired a failed shaft.");
            var local = g.BuildRoom("service-room", 9, 0); Pass(local); Pass(g.SetStaff(local.EntityId!.Value, 2));
            g.Advance(300);
            int remaining = g.Transport.MaintenanceFor(1)!.WorkRemaining;
            Check(remaining is > 0 and < 30, "On-duty staff did not advance physical-site coverage.");
            var copy = GameSession.Deserialize(catalog, rules, locations, g.Serialize());
            g.Advance(1800); copy.Advance(1800);
            Check(g.Serialize() == copy.Serialize(), "Repair progress changed across save/load.");
            Check(g.Transport.MaintenanceFor(1)!.Wear == 0 && !g.Transport.Banks.Single().IsOutOfService, "The repaired bank did not reopen.");
            Check(g.World.Ledger.Count(e => e.Description.Contains("Bank 1 elevator parts")) == 1, "The repair posted more or less than once.");
        }));

        cases.Add(("Lift maintenance prevents failures on request and ignores missing wear metadata in an older save", () =>
        {
            var g = NewTower();
            UseLift(g, LiftMaintenance.UnitsPerPoint);
            var legacy = JsonNode.Parse(g.Serialize())!;
            var equipment = legacy["transport"]!["banks"]![0]!["liftMaintenance"]!.AsObject();
            foreach (var key in new[] { "wearUnits", "windowUsed", "windowStart" }) equipment.Remove(key);
            var older = GameSession.Deserialize(catalog, rules, locations, legacy.ToJsonString());
            Check(older.Transport.MaintenanceFor(1) is { Wear: 1, WearUnits: 0, WindowUsed: 0, WindowStart: 0 },
                "Existing wear was not preserved on an older save.");
            legacy["transport"]!["banks"]![0]!.AsObject().Remove("liftMaintenance");
            var old = GameSession.Deserialize(catalog, rules, locations, legacy.ToJsonString());
            Check(old.Transport.MaintenanceFor(1)!.Wear == 0, "Previous saves should start with sound equipment.");
            var depot = g.BuildRoom("service-room", 8, 0); Pass(depot); Pass(g.SetStaff(depot.EntityId!.Value, 1));
            Pass(g.RequestLiftService(1)); Check(!g.RequestLiftService(1).Success, "Duplicate preventive order accepted.");
            g.Advance(660);
            Check(g.Transport.MaintenanceFor(1) == new LiftMaintenance(0, 0, null, false) &&
                !g.Transport.Banks.Single().IsOutOfService, "Preventive maintenance failed to reset the wear window.");
            var parts = g.World.Ledger.Single(e => e.Description.Contains("Bank 1 elevator parts"));
            Check(parts.AmountMinor == -g.LiftServicePrice(false), "Preventive parts were billed incorrectly.");
        }));
    }

    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new Exception(message); }
}
