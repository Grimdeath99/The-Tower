using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

internal static class GameSessionUtilityCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Utilities live: two-bay placement and rejected purchase preserve balances", Purchase));
        cases.Add(("Utilities live: forecast pressure and dry inlet at a 36F hotel", Hotel));
        cases.Add(("Utilities live: reserve, priority, closure, relocation and outage continue on load", Battery));
        cases.Add(("Utilities live: exhausted battery reads empty before and after reload", Exhaustion));
        cases.Add(("Utilities live: one fuel delivery across an outage save", Refuel));
        cases.Add(("Utilities live: data loss affects satisfaction independently of basic service", DataQuality));
        cases.Add(("Utilities live: protected roof, relocation and blocked output", Roof));
        cases.Add(("Utilities live: remote solar needs a dedicated service connection", Bridge));
        cases.Add(("Utilities live: one repair kit shortens on-site work and survives reload", Repair));

        cases.Add(("Utilities live: risers cross a three-level street lobby", LobbyRisers));
        cases.Add(("Utilities live: chutes lose collection when the depot is removed", Chute));
        cases.Add(("Utilities live: a full pressure zone offers no impossible build", NoPumpSpace));

        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }
        static CommandResult Must(CommandResult result)
        {
            Check(result.Success, result.Message);
            return result;
        }
        static long Build(GameSession game, string kind, int x, int floor)
            => Must(game.BuildRoom(kind, x, floor)).EntityId!.Value;
        GameSession Tower(int floors)
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.BuildLobby(0, 0, 28, 1));
            for (int f = 1; f <= floors; f++) Must(game.BuildFloorSpan(f, 0, 28));
            return game;
        }
        GameSession Reload(GameSession game)
        {
            string snapshot = game.Serialize();
            var restored = GameSession.Deserialize(catalog, rules, locations, snapshot);
            Check(snapshot == restored.Serialize(), "Loading changed the saved plant or posted an extra transaction.");
            return restored;
        }

        void Purchase()
        {
            var game = Tower(1);
            string start = game.Serialize();
            var offer = Must(game.ValidateRoom("floor-network-cabinet", 15, 1));
            Check(offer.CostMinor == 85_000 && game.Serialize() == start, "Placement quote mutated state or price");
            long cash = game.World.CashMinor;
            long cabinet = Build(game, "floor-network-cabinet", 15, 1);
            Check(game.World.Rooms.Single(r => r.Id == cabinet).X == 15
                && game.World.CashMinor == cash - offer.CostMinor, "Two-bay placement charged twice");
            string saved = game.Serialize();
            Check(!game.BuildRoom("battery-bank", 16, 1).Success && game.Serialize() == saved,
                "An occupied second bay admitted another machine");
            Must(game.ValidateRoom("battery-bank", 17, 1));
            var refund = game.QuoteDemolition(cabinet).NetMinor;
            cash = game.World.CashMinor;
            Must(game.DemolishRoom(cabinet));
            Check(game.World.CashMinor == cash + refund && game.UtilityInfo(cabinet) == null, "Incorrect salvage or stale meter");
            Reload(game);
        }

        void Hotel()
        {
            var game = Tower(36);
            Must(game.Transport.InstallBank(new(1, 23, 0, 36, [0, 21, 36], TypeId: "express"), rules.ElevatorCostMinor));
            Build(game, "floor-network-cabinet", 10, 36);
            long hotel = Build(game, "hotel-room", 2, 36);
            var issue = game.UtilityInfo(hotel, "Water")!;
            Check(issue.Status.Contains("Pressure") && issue.Suggestion == "pressure-booster",
                "Hotel must report insufficient pressure and a tested remedy: " + issue.Status);
            var saved = game.Serialize();
            var dry = game.ForecastUtility("pressure-booster", 4, 25);
            var good = game.ForecastUtility("pressure-booster", 4, 21);
            Check(dry.Message.Contains("Dry inlet") && dry.Consumers.Length == 0, "Dry inlet offered service");
            Check(good.Draw == 5 && good.Floors.Contains(36) && good.Consumers.Contains(hotel)
                && saved == game.Serialize(), "Preview omitted the hotel or posted an order");
            long pump = Build(game, "pressure-booster", 4, 21);
            game.Advance(30);
            game = Reload(game);
            Check(game.FittingUtility(pump) && !game.HasUtilities(hotel), "Unfinished booster delivered water");
            game.Advance(30);
            Check(!game.FittingUtility(pump) && game.HasUtilities(hotel), "Live inlet failed to reach floor 36");
            Must(game.SetOpen(pump, false));
            Check(!game.HasUtilities(hotel), "Shut booster kept delivering water");
            Must(game.SetOpen(pump, true));
            Check(game.HasUtilities(hotel), "Reopening did not refresh the hotel branch");
        }

        void LobbyRisers()
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.BuildLobby(0, 0, 28, 3));
            Must(game.BuildFloorSpan(3, 0, 28));
            long bank = Build(game, "battery-bank", 4, 3);
            game.Advance(120);
            Check(game.InventoryFor(bank).Stored > 0, "Street lobby interrupted the city feeder");
        }

        void Chute()
        {
            var game = Tower(1);
            Check(!game.ValidateRoom("waste-chute-inlet", 5, 1).Success, "Missing depot accepted");
            long depot = Build(game, "waste", 30, 0);
            long inlet = Build(game, "waste-chute-inlet", 5, 1);
            game.Advance(60);
            Check(game.UtilityInfo(inlet)!.State == "Served", "Chute cannot see collection floor");
            Must(game.DemolishRoom(depot));
            Check(Reload(game).UtilityInfo(inlet)!.State == "Disconnected", "Removed depot still connected");
        }

        void NoPumpSpace()
        {
            var game = Tower(36);
            Must(game.Transport.InstallBank(new(1, 23, 0, 36, [0, 21, 36], TypeId: "express"), rules.ElevatorCostMinor));
            long hotel = Build(game, "hotel-room", 2, 36);
            for (int floor = 21; floor <= 24; floor++)
                for (int x = 0; x < 27; x += 3)
                    Build(game, "battery-bank", x, floor);
            Check(game.UtilityInfo(hotel, "Water") is { State:"Constrained", Suggestion:null },
                "Suggested a booster with no space on any usable floor");
        }

        void Battery()
        {
            var game = Tower(1);
            long battery = Build(game, "battery-bank", 4, 1);
            Must(game.SetUtilityPriority(battery, 2));
            game.Advance(180);
            double charge = game.InventoryFor(battery).Stored;
            Check(charge > 0 && game.UtilityExpenseTodayMinor > 0, "No electricity charge");
            Must(game.SetUtilitySupply("Grid", false));
            game.Advance(60);
            double remaining = game.InventoryFor(battery).Stored;
            Check(remaining > 0 && remaining < charge, "No battery discharge during blackout");
            Must(game.SetOpen(battery, false));
            game = Reload(game);
            Check(!game.GridOnline && game.UtilityInfo(battery) is { Priority: 2, State: "Offline" },
                "Lost the outage, shutdown or dispatch priority");
            game.Advance(60);
            Check(game.InventoryFor(battery).Stored == remaining, "Closed battery discharged");
            var moved = Must(game.MoveUtility(battery, 12, 1)).EntityId!.Value;
            game = Reload(game);
            Check(game.InventoryFor(moved).Stored == remaining && game.InventoryFor(battery).Stored == 0
                && game.UtilityInfo(moved)?.Priority == 2, "Move duplicated or reset the reserve");
            Must(game.SetOpen(moved, true));
            var copied = Reload(game);
            game.Advance(120);
            copied.Advance(120);
            Check(game.Serialize() == copied.Serialize(), "Reload changed outage continuation");
        }

        void Exhaustion()
        {
            var game = Tower(1);
            long battery = Build(game, "battery-bank", 4, 1);
            long lobby = game.World.Rooms.Single(r => r.DefinitionId == "lobby").Id;
            game.Advance(60);
            Check(game.InventoryFor(battery).Stored > 0, "Surplus did not charge the bank");
            Must(game.SetUtilitySupply("Grid", false));
            for (int i = 0; i < 120 && game.InventoryFor(battery).Stored > 1e-8; ++i) game.Advance(60);
            var reading = game.UtilityInfo(battery);
            Check(reading is { Status: "Empty" } && !game.HasUtilities(lobby) && reading == Reload(game).UtilityInfo(battery),
                "A spent battery continued to supply power until the next interval");
            Must(game.SetUtilitySupply("Grid", true));
            game.Advance(60);
            Check(game.HasUtilities(lobby) && game.InventoryFor(battery).Stored > 0, "Bank failed to recharge");
        }

        void Refuel()
        {
            var game = Tower(0);
            long generator = Build(game, "standby-generator", 30, 0);
            Must(game.SetUtilitySupply("Grid", false));
            game.Advance(600);
            double missing = 1080 - game.InventoryFor(generator).Stored;
            Check(missing > 0, "No fuel consumed during blackout");
            Must(game.RequestUtilityDelivery(generator));
            Check(!game.RequestUtilityDelivery(generator).Success, "Duplicate fuel order");
            game = Reload(game);
            Must(game.SetUtilitySupply("Grid", true));
            game.Advance(1799);
            Check(game.InventoryFor(generator).Stored < 1080, "Early fuel delivery");
            game.Advance(1);
            game = Reload(game);
            game.Advance(60);
            var receipts = game.World.Ledger.Where(e => e.EntityId == generator && e.Category == "Operations.UtilitySupply").ToArray();
            Check(game.InventoryFor(generator).Stored == 1080 && receipts.Length == 1 &&
                  receipts[0].AmountMinor == -(long)Math.Round(missing * 65), "Delivery amount or price changed on reload");
        }

        void DataQuality()
        {
            var game = Tower(1);
            Build(game, "floor-network-cabinet", 4, 1);
            long lobby = game.World.Rooms.Single(r => r.DefinitionId == "lobby").Id;
            game.Advance(60);
            Must(game.SetUtilitySupply("Fibre", false));
            Check(game.HasUtilities(lobby) && game.DemandFor(lobby).Factors.Any(f => f.Score < 100) &&
                game.DemandFor(lobby).Reasons.Any(s => s.StartsWith("Utility service")),
                "Loss of fibre did not reach satisfaction independently of essential water and electricity");
            Must(game.SetUtilitySupply("Fibre", true));
            Check(!game.DemandFor(lobby).Reasons.Any(s => s.StartsWith("Utility service")),
                "Restored service still penalizes the room");
        }

        void Roof()
        {
            var game = Tower(1);
            long solar = Build(game, "rooftop-solar-array", 0, 1);
            game.Advance(60);
            Check(game.UtilityInfo(solar)!.Utilization > 0, "Morning solar output missing");
            var saved = game.Serialize();
            Check(!game.BuildFloorSpan(2, 0, 6).Success && saved == game.Serialize(),
                "Floor covered a protected roof without warning");
            solar = Must(game.MoveUtility(solar, 8, 1)).EntityId!.Value;
            Must(game.BuildFloorSpan(2, 0, 6));
            Check(!game.ValidateRoom("rooftop-solar-array", 0, 1).Success, "Panel permitted below a slab");
            game.Advance(60);
            Must(game.World.BuildFloorSpan(2, 8, 14)); // Existing tower with later obstruction.
            Check(game.UtilityInfo(solar) is { State: "Offline", Utilization: 0 }, "Buried solar still feeding the grid");
        }

        void Repair()
        {
            (long Travel, long Work) Dispatch(bool stock)
            {
                var game = Tower(0);
                Build(game, "service-room", 30, 0);
                long store = Build(game, "spare-parts-store", 37, 0);
                long target = Build(game, "battery-bank", 50, 0);
                game.Advance(120);
                if (!stock) Must(game.SetOpen(store, false));
                Must(game.RequestUtilityRepair(target));
                Check(!game.RequestUtilityRepair(target).Success && game.ServiceTasks.Count(t => t.RoomId == target) == 1,
                    "Repeated inspection created another order");
                Check(game.InventoryFor(store).Stored == 20, "Dispatched crew used the kit before arriving");
                for (int i = 0; i < 1800 && game.ServiceTaskForRoom(target)?.Status != ServiceTaskStatus.InProgress; i++)
                    game.Step();
                var job = game.ServiceTaskForRoom(target);
                Check(job is { Status: ServiceTaskStatus.InProgress } && job.KitUsed == stock,
                    "Technician did not reach the utility room or used an unavailable kit");
                long travel = job!.UpdatedTick - job.CreatedTick;
                long duration = job.WorkDueTick!.Value - job.UpdatedTick;
                game = Reload(game);
                game.Advance((int)duration + 1);
                Check(game.InventoryFor(store).Stored == (stock ? 19 : 20) &&
                    game.ServiceTasks.Single(t => t.Id == job.Id).Status == ServiceTaskStatus.Completed,
                    "Replayed kit debit or incomplete repair");
                return (travel, duration);
            }
            var basic = Dispatch(false);
            var equipped = Dispatch(true);
            Check(basic.Travel > 0 && basic.Travel == equipped.Travel &&
                basic.Work - basic.Work / 4 == equipped.Work, "A repair kit changed travel or discounted work incorrectly");
        }

        void Bridge()
        {
            var game = Tower(0);
            for (int floor = 1; floor <= 2; floor++)
            {
                Must(game.BuildFloorSpan(floor, 0, 10));
                Must(game.BuildFloorSpan(floor, 18, 28));
            }
            Must(game.SetUtilitySupply("Grid", false));
            Build(game, "rooftop-solar-array", 0, 2);
            long battery = Build(game, "battery-bank", 22, 2);
            Must(game.BuildSkyLobby(1, 4, 10, 1));
            Must(game.BuildSkyLobby(1, 18, 24, 1));
            game.Advance(catalog.SkyRates.LobbyWorkTicks);
            long bridge = Must(game.BuildSkybridge(1, 9, 18)).EntityId!.Value;
            game.Advance(catalog.SkyRates.BridgeWorkTicks + 60);
            Check(game.InventoryFor(battery).Stored == 0, "Bridge carried power without a service trunk");
            Must(game.SetUtilityLink(bridge, true));
            game = Reload(game);
            Check(game.UtilityLink(bridge), "Missing physical connection after reload");
            game.Advance(60);
            double charged = game.InventoryFor(battery).Stored;
            Check(charged > 0, "Connected wings could not share solar");
            Must(game.SetUtilityLink(bridge, false));
            game.Advance(60);
            Check(game.InventoryFor(battery).Stored == charged, "Remote solar reached a disconnected wing");
        }
    }
}
