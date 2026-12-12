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
                int from = g.Transport.Cars[0].Floor, to = 1 - from;
                Pass(g.Transport.RequestJourney(9001, from, 25, to, 25, false, 1200));
                for (int t = 0; t < 120 && g.Transport.JourneyFor(9001)?.State != JourneyState.Arrived; t++) g.Step();
                Check(g.Transport.JourneyFor(9001)?.State == JourneyState.Arrived, "The sampled journey failed to arrive.");
                Pass(g.Transport.ForgetJourney(9001));
            }
        }

        cases.Add(("Lift maintenance warns before a fault, requires a reachable crew, and settles one repair after loading mid-work", () =>
        {
            var g = NewTower();
            UseLift(g, 100);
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
            UseLift(g, 10);
            var legacy = JsonNode.Parse(g.Serialize())!;
            legacy["transport"]!["banks"]![0]!.AsObject().Remove("liftMaintenance");
            var old = GameSession.Deserialize(catalog, rules, locations, legacy.ToJsonString());
            Check(old.Transport.MaintenanceFor(1)!.Wear == 0, "Previous saves should start with sound equipment.");
            var depot = g.BuildRoom("service-room", 8, 0); Pass(depot); Pass(g.SetStaff(depot.EntityId!.Value, 1));
            Pass(g.RequestLiftService(1)); Check(!g.RequestLiftService(1).Success, "Duplicate preventive order accepted.");
            g.Advance(660);
            Check(g.Transport.MaintenanceFor(1)!.Wear == 0 && !g.Transport.Banks.Single().IsOutOfService, "Preventive maintenance failed.");
            var parts = g.World.Ledger.Single(e => e.Description.Contains("Bank 1 elevator parts"));
            Check(parts.AmountMinor == -g.LiftServicePrice(false), "Preventive parts were billed incorrectly.");
        }));
    }

    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new Exception(message); }
}
