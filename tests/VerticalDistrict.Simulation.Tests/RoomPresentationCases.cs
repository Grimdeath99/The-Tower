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

        cases.Add(("Room presentation: equipment construction with no tenant or premature supply", () =>
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.BuildLobby(0, 0, 6, 1));
            int x = 6;
            foreach (var d in UtilityCatalog.All)
            {
                // Structural gallery only. The permit tests cover roof and basement restrictions.
                Must(game.World.BuildRoom(d.Id, x, 0));
                x += d.Width;
            }
            game.SynchronizeConstruction();
            var before = game.Serialize();
            var profiles = game.RoomPresentations;
            foreach (var item in game.World.Rooms.Where(r => UtilityCatalog.IsRoom(r.DefinitionId)))
            {
                var room = profiles[item.Id];
                Check(room is { State: RoomVisualState.Construction, Inside: 0, OutsideQueue: 0,
                    Profile.Activity: RoomActivityPolicy.Plant, Powered: false } && !game.HasUtilities(item.Id)
                    && room.Profile == RoomVisualProfile.For(item.DefinitionId),
                    $"Incorrect equipment presentation in {item.DefinitionId}.");
            }
            Check(before == game.Serialize(), "Equipment inspection changed the tower.");
        }));

        cases.Add(("Room presentation: legacy profiles, slot allocation, paused edits and snapshot isolation", () =>
        {
            // Before the first metered installation, the original plants still allocate room slots.
            var legacy = catalog.Definitions.Where(d => d.Utility == null).ToArray();
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            int municipal = game.UtilityCapacity;
            int plantCapacity = rules.For("utility-room")!.Capacity;
            // The same stair column serves each level. Reserve the landing even for floors
            // packed via World.BuildRoom, which intentionally bypasses the route permits.
            const int stairBay = 0;
            int firstRoom = game.Transport.FootprintsFor(new StairDefinition(0, stairBay)).Max(f => f.X + f.Width);
            int x = firstRoom, floor = 0, extraPlants = 0;
            // Count the extra plants themselves as consumers. Keep the fixture just
            // large enough for removing one staff allocation to cut power at the end.
            while (legacy.Length + extraPlants > municipal + (extraPlants + 1) * plantCapacity)
            {
                Must(game.World.BuildRoom("utility-room", x, 0));
                x += catalog.Get("utility-room").Width;
                extraPlants++;
            }
            // Adding a plant can lower utilization below the busy threshold. Keep
            // this fixture above it without changing the game's staffing rules.
            int slots = (extraPlants + 1) * plantCapacity;
            int busyLoad = (slots * RoomVisualProfile.For("utility-room").BusyPercent + 99) / 100;
            int extraLoads = Math.Max(0, municipal + busyLoad - legacy.Length - extraPlants);
            for (int i = 0; i < extraLoads; i++)
            {
                Must(game.World.BuildRoom("office", x, 0));
                x += catalog.Get("office").Width;
            }
            var ids = new Dictionary<string, long>();
            // A commissioned public room at the end verifies a utility loss still forces closure.
            // An upper hotel suite is a private void. Place these after the offices
            // so no office entrance is cut off from the stair when the catalogue grows.
            foreach (var def in legacy.OrderBy(d => d.Id == "public-restroom" ? 2 :
                         d.Height > 1 && HotelCatalog.Find(d.Id) != null ? 1 : 0).ThenBy(d => d.Height))
            {
                if (def.Id == "subway")
                {
                    for (int level = -1; level >= -def.Height; level--)
                    {
                        Must(game.World.BuildFloorSpan(level, 0, firstRoom + def.Width));
                        Must(game.Transport.BuildStair(level, stairBay, rules.StairCostMinor));
                    }
                    ids.Add(def.Id, Must(game.World.BuildRoom(def.Id, firstRoom, -def.Height)));
                    continue;
                }
                if (x + def.Width > game.World.SiteWidth)
                {
                    // Skip every occupied row, including upper levels of duplexes.
                    x = firstRoom;
                    int next = game.World.Floors.Max() + 1;
                    Must(game.World.BuildFloor(next));
                    while (floor < next) Must(game.Transport.BuildStair(floor++, stairBay, rules.StairCostMinor));
                }
                for (int level = game.World.Floors.Max() + 1; level < floor + def.Height; level++)
                    Must(game.World.BuildFloor(level));
                ids.Add(def.Id, Must(game.World.BuildRoom(def.Id, x, floor)));
                x += def.Width;
            }
            // The final suite may reserve floors above the last row of entrances.
            while (floor < game.World.Floors.Max())
                Must(game.Transport.BuildStair(floor++, stairBay, rules.StairCostMinor));
            game.SynchronizeConstruction();
            var before = game.Serialize();
            var all = game.RoomPresentations;
            Check(all.Count == legacy.Length + extraPlants + extraLoads, "Missing presentation.");
            foreach (var (name, id) in ids)
            {
                var room = all[id];
                Check(room.Room.DefinitionId == name && room.Inside == 0 && room.OutsideQueue == 0
                    && room.Powered == game.HasUtilities(id) && room.Profile == RoomVisualProfile.For(name),
                    $"Incorrect initial facts in {name}.");
                var definition = catalog.Get(name);
                // This gallery uses only stairs. An accessible listing needs a step-free round trip.
                bool missingLift = HotelCatalog.Find(name)?.StepFree == true && room.Room.Floor != 0;
                if (missingLift)
                    Check(room is { State: RoomVisualState.Closed, Hotel: HotelReadiness.Unavailable,
                        ClosureReason: "No step-free route" }, $"Incorrect step-free warning for {name}.");
                Check((room.State == RoomVisualState.Vacant) == (name == "office" || definition.Local?.Role == "Office" ||
                    definition.Operations.Model == "Hotel" && !missingLift || definition.Residential != null),
                    $"Wrong initial vacancy policy for {name}.");
                if (definition.Office != null)
                    Check(room.State == RoomVisualState.Construction && room.Capacity == definition.Office.Capacity
                        && game.BlockedOfficeFloor(id) == null, $"Missing office fit-out or door in {name} at {room.Room.X}/{room.Room.Floor}. Blocked level {game.BlockedOfficeFloor(id)}, state {room.State}, capacity {room.Capacity} vs {definition.Office.Capacity}.");
                if (definition.Service is { } service)
                    Check(service.IsOperations
                        ? room.Profile.Activity == RoomActivityPolicy.Dispatch && room.Capacity == 0
                        : room.Profile.Activity == RoomActivityPolicy.PublicService && room.Capacity == service.Capacity,
                        $"Visitor places and dispatch slots mixed up for {name}.");
                if (definition.Residential != null)
                    Check(room.Profile.Activity == RoomActivityPolicy.Household && room.Capacity == definition.Operations.Capacity &&
                        room.Label == (definition.Operations.Model == "Home" ? "For rent" : "For sale"),
                        $"Wrong residential listing or capacity for {name}.");
            }
            long plant = ids["utility-room"];
            Check(all[plant] is { State: RoomVisualState.Busy, Workload: > 0, Inside: 0 }
                && all[plant].Workload == all.Count - municipal, "Utility slots confused with people.");
            Check(before == game.Serialize(), "Presentation changed a save.");
            Must(game.SetStaff(plant, 0));
            long last = ids["public-restroom"];
            Check(game.PresentationFor(plant).ClosureReason == "Understaffed" && all[last].Powered
                && game.PresentationFor(last) is { Powered: false, State: RoomVisualState.Closed,
                    ClosureReason: "Utility capacity exceeded" },
                "Paused staffing did not update utility supply.");
            Must(game.SetStaff(plant, 1));
            Must(game.SetOpen(ids["lobby"], false));
            Check(game.PresentationFor(plant).ClosureReason == "No route from a ground lobby", "Paused closure left stale access.");
            Must(game.SetOpen(ids["lobby"], true));
            Must(game.DemolishRoom(plant));
            Check(!game.RoomPresentations.ContainsKey(plant) && all[plant].Workload > 0,
                "Demolition leaked a room or rewrote an already returned snapshot.");
        }));

        cases.Add(("Leisure: all 24 visual states follow the exact paid audience threshold", () =>
        {
            foreach (var venue in LeisureCatalog.Venues)
            {
                var profile = RoomVisualProfile.For(venue.Id);
                for (int guests = 0; guests <= venue.Capacity; guests++)
                {
                    var expected = guests == 0 ? RoomVisualState.Quiet
                        : guests >= Math.Ceiling(venue.Capacity * 2m / 3) ? RoomVisualState.Busy : RoomVisualState.SomePeople;
                    foreach (bool wasBusy in new[] { false, true })
                        Check(profile.ResolveActivity(guests, venue.Staff, venue.Capacity, venue.Capacity, 0, 0, wasBusy)
                            == expected, $"{venue.Name}: wrong display for {guests} admitted guests.");
                }
            }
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
