using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class RoomPresentationCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new Exception(message);
        }
        static long Must(CommandResult result)
        {
            Check(result.Success, result.Message);
            return result.EntityId ?? 0;
        }

        cases.Add(("Room presentation: all profiles, slot allocation, paused edits and snapshot isolation", () =>
        {
            // Structural fixture includes every location's definitions together, without changing permits.
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.World.BuildFloor(1));
            int x = 0, floor = 0;
            var ids = new Dictionary<string, long>();
            foreach (var def in catalog.Definitions)
            {
                if (x + def.Width > game.World.SiteWidth)
                {
                    // The expanded catalogue exceeds a single 256-bay slab.
                    // Start beyond the double-height atrium and connect the spillover.
                    x = game.World.SiteWidth / 2;
                    Must(game.Transport.BuildStair(floor++, x, rules.StairCostMinor));
                }
                ids.Add(def.Id, Must(game.World.BuildRoom(def.Id, x, floor)));
                x += def.Width;
            }
            game.SynchronizeConstruction();
            var before = game.Serialize();
            var all = game.RoomPresentations;
            Check(all.Count == catalog.Definitions.Count, "Missing presentation.");
            foreach (var (name, id) in ids)
            {
                var room = all[id];
                Check(room.Room.DefinitionId == name && room.Inside == 0 && room.OutsideQueue == 0
                    && room.Powered == game.HasUtilities(id) && room.Profile == RoomVisualProfile.For(name),
                    $"Incorrect initial facts in {name}.");
                Check((room.State == RoomVisualState.Vacant) == (name is "office" or "studio" or "condo" or "hotel-room"),
                    $"Wrong initial vacancy policy for {name}.");
            }
            long plant = ids["utility-room"];
            // 33 rooms beyond the municipal supply use more than 80% of 40 plant slots.
            Check(all[plant] is { State: RoomVisualState.Busy, Workload: > 0, Inside: 0 }
                && all[plant].Workload == all.Count - 16, "Utility slots confused with people.");
            Check(before == game.Serialize(), "Presentation changed a save.");
            Must(game.SetStaff(plant, 0));
            Check(game.PresentationFor(plant).ClosureReason == "Understaffed" && all[ids.Values.Last()].Powered
                && !game.PresentationFor(ids.Values.Last()).Powered,
                "Paused staffing did not update utility supply.");
            Must(game.SetStaff(plant, 1));
            Must(game.SetOpen(ids["lobby"], false));
            Check(game.PresentationFor(plant).ClosureReason == "No route from a ground lobby", "Paused closure left stale access.");
            Must(game.SetOpen(ids["lobby"], true));
            Must(game.DemolishRoom(plant));
            Check(!game.RoomPresentations.ContainsKey(plant) && all[plant].Workload > 0,
                "Demolition leaked a room or rewrote an already returned snapshot.");
        }));

        cases.Add(("Room presentation: crowd hysteresis, small capacities and queue-only demand", () =>
        {
            var office = RoomVisualProfile.For("office");
            RoomVisualState State(int occupied, int capacity, bool wasBusy) =>
                office.ResolveActivity(occupied, 0, capacity, 0, 0, 0, wasBusy);
            Check(State(6, 8, false) == RoomVisualState.Busy && State(5, 8, true) == RoomVisualState.Busy
                && State(5, 8, false) == RoomVisualState.SomePeople && State(4, 8, true) == RoomVisualState.SomePeople,
                "Busy thresholds unstable.");
            Check(State(0, 8, true) == RoomVisualState.Quiet && State(1, 1, false) == RoomVisualState.SomePeople
                && State(2, 0, true) == RoomVisualState.SomePeople, "Invalid use of occupancy ratio.");
            Check(RoomVisualProfile.For("shop").ResolveActivity(0, 0, 6, 2, 0, 1, false) == RoomVisualState.Busy
                && RoomVisualProfile.For("hotel-room").ResolveActivity(1, 0, 1, 0, 0, 0, true) == RoomVisualState.SomePeople,
                "Counter or single-guest policy incorrect.");
        }));

        cases.Add(("Room presentation: activity hold expires even with continuous reads", () =>
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.BuildRoom("lobby", 0, 0));
            long plant = Must(game.BuildRoom("utility-room", 6, 0));
            // 48 commissioned rooms use 16 municipal slots plus 32 out of 40 from this plant.
            long last = 0;
            for (int i = 0; i < 46; i++) last = Must(game.BuildRoom("public-restroom", 10 + 2 * i, 0));
            Check(game.PresentationFor(plant) is { State: RoomVisualState.Busy, Inside: 0, Workload: 32 },
                "Busy plant invented people or ignored served demand.");
            Must(game.DemolishRoom(last));
            for (int i = 0; i <= 30; i++)
            {
                Check(game.PresentationFor(plant) is { State: RoomVisualState.Busy, Workload: 31 },
                    "Hysteresis did not retain demand near the boundary.");
                game.Step();
            }
            Check(game.PresentationFor(plant) is { State: RoomVisualState.Active, Workload: 31 },
                "A visual read refreshed a stale activity hold.");
        }));

        cases.Add(("Room presentation: real arrivals, separate instances, no render-dependent gameplay or save changes", () =>
        {
            var game = InhabitedScenario.Create(catalog, rules, locations);
            long Room(string definition) => game.World.Rooms.Single(r => r.DefinitionId == definition).Id;
            long office = Room("office"), lobby = Room("lobby"), shop = Room("shop");
            long other = Must(game.BuildRoom("office", 28, 0)); // ground level, beyond the depot
            Must(game.SetPrice(other, 100_000_000));
            Check(game.PresentationFor(office).State == RoomVisualState.Vacant
                && game.PresentationFor(shop).State == RoomVisualState.Closed, "Wrong opening states.");
            game.Advance(300);
            Check(game.PresentationFor(office) is { State: RoomVisualState.Quiet, Inside: 0, Assignment: "Leased" }
                && game.PresentationFor(lobby).Inside >= 8, "Lease teleported commuters to their desks.");
            var restored = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            bool some = false;
            for (int i = 0; i < 600; i++)
            {
                game.Step();
                var room = game.PresentationFor(office);
                some |= room.State == RoomVisualState.SomePeople;
                Check(room.Inside == game.Occupancy(office)
                    && room.Occupants.All(p => game.RoomForPerson(p.Id) == room
                        && game.Transport.JourneyFor(p.Id)?.State == JourneyState.Arrived),
                    "Occupants counted before arrival or bound to two rooms.");
            }
            restored.Advance(600);
            Check(game.Serialize() == restored.Serialize(), "Render reads changed the simulation or RNG.");
            Check(some && game.PresentationFor(office).State == RoomVisualState.Busy
                && game.PresentationFor(other).State == RoomVisualState.Vacant, "Two offices shared state.");
            Must(game.SetOpen(office, false));
            Check(game.PresentationFor(office) is { State: RoomVisualState.Closed, Inside: 8 },
                "Closure hid workers before the simulation started departures.");
            game = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            Check(game.PresentationFor(office) is { State: RoomVisualState.Closed, Inside: 8 }, "Closed state lost after load.");
            game.Advance(2 * 3600 + 300 - (int)game.Tick);
            Check(game.PresentationFor(shop) is { State: RoomVisualState.Quiet, Inside: 0 }, "Empty shop classified as vacant.");
        }));

        cases.Add(("Room presentation: instant placement and tall lobby extension retain one ground surface", () =>
        {
            foreach (int height in new[] { 1, 2, 3 })
            {
                var game = new GameSession(catalog, rules, locations, sandbox: true);
                var quote = game.QuoteLobby(0, 1, 6, height);
                long cash = game.World.CashMinor, id = Must(game.BuildLobby(0, 1, 6, height));
                Check(game.PresentationFor(id) is { State: RoomVisualState.Quiet, Inside: 0 }
                    && cash - game.World.CashMinor == quote.Check.CostMinor && game.Tick == 0, "Build timing or cost changed.");
                Must(game.BuildLobby(0, 1, 80, height));
                var hall = game.RoomPresentations.Values.Single();
                Check(hall.Room.Id == id && hall.Room.LobbyWidth == 79 && hall.Room.LobbyHeight == height,
                    "Lobby extension made a second hall or lost its footprint.");
                Must(game.BuildRoom("office", 82, 0));
                game.Advance(300);
                Check(game.PresentationFor(id).Inside == 8 && game.PresentationFor(id).Occupants.All(p =>
                    game.Transport.JourneyFor(p.Id)?.DrawFloor == 0), "Passengers entered a lobby void.");
            }
        }));
    }
}
