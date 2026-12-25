using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

internal static class LocalTowerCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Local towers: lobby-only starts keep the selected mode and site", () =>
        {
            foreach (bool sandbox in new[] { false, true })
            {
                var game = LocalTowerScenario.LobbyOnly(catalog, rules, locations, "hawaii", "waterfront", sandbox);
                Check(game.Sandbox == sandbox && game.World.Rank == (sandbox ? 7 : 1), "Wrong lobby mode.");
                Check(game.LocationId == "hawaii" && game.SiteId == "waterfront", "Wrong lobby site.");
                Check(game.HasGroundLobby && game.World.Rooms.Count == 1 && game.World.Floors.Count == 1 &&
                    game.Transport.Banks.Count == 0, "Lobby-only layout contains other construction.");
                var lobby = game.World.Rooms.Single();
                var deck = ConstructionWorld.SpanMask(0, 40);
                Check(lobby.X == 16 && game.World.RoomWidth(lobby) == 8 && game.GroundFrontage() == deck &&
                    game.ForkForSimulation().GroundFrontage() == deck, "Lobby-only ground deck geometry.");
                Check(TowerPreview.Capture(game).Parts.Any(part => part is { Type: TowerPreview.Kind.Slab, Floor: 0, X: 0, Width: 40 }),
                    "Save preview lost the ground deck.");
                game = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
                Check(game.GroundFrontage() == deck, "Save lost the starter deck.");
                Check(game.BuildFloorSpan(1, 0, 44).Success, "Cannot build above the lobby.");
                Check(game.GroundFrontage() == ConstructionWorld.SpanMask(0, 44), "Upper slab did not extend the deck.");
            }
        }));
        cases.Add(("Local towers: Tokyo lobby accepts the guide's home and imported restaurants", () =>
        {
            var game = LocalTowerScenario.LobbyOnly(catalog, rules, locations, "tokyo", "central", sandbox: true);
            var bar = LocalRoomCatalog.All.Single(room => room.Name == "Canal Takoyaki Bar");
            var cafe = LocalRoomCatalog.All.Single(room => room.Name == "Cloud Cake Café");
            Check(game.BuildRoom(bar.Id, 0, 0).Success && game.BuildRoom(cafe.Id, 35, 0).Success,
                "The example five-bay food counters could not use both ends of G.");
            var saved = game.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, saved);
            Check(loaded.Serialize() == saved && loaded.GroundFrontage() == ConstructionWorld.SpanMask(0, 40),
                "The imported café or deck changed on reload.");
            Check(loaded.BuildRoom(bar.Id, 40, 0).Success && loaded.GroundFrontage() == ConstructionWorld.SpanMask(0, 45),
                "Building next to the starter deck should extend the frontage.");
            var plain = new GameSession(catalog, rules, locations);
            Check(plain.GroundFrontage() == 0 && !plain.Serialize().Contains("hasStarterDeck"),
                "Ordinary foundations acquired a starter deck.");
        }));
        cases.Add(("Local towers: all 13 furnished layouts have a usable route, utilities and staff", () =>
        {
            foreach (var city in locations.Locations)
            {
                var game = LocalTowerScenario.Furnished(catalog, rules, locations, city.Id, city.Sites[0].Id);
                Check(game.Sandbox && game.World.Rank == 7 && game.LocationId == city.Id, city.Name);
                Check(game.World.Floors.Count == 9 && Enumerable.Range(1, 8).All(floor =>
                    game.World.FloorMask(floor) == ConstructionWorld.SpanMask(0, 44)), "Wrong slabs in " + city.Name);
                Check(game.Transport.Banks.Any(bank => bank.Definition.TypeId == "express" &&
                    bank.Definition.Stops.SequenceEqual([0, 7])), "Missing shopping express in " + city.Name);
                var rooms = game.World.Rooms.Where(room => catalog.Get(room.DefinitionId).Local != null).ToArray();
                Check(rooms.Length == 18 && rooms.Select(room => room.DefinitionId).Distinct().Count() == 18,
                    "Incomplete local selection in " + city.Name);
                foreach (var room in rooms)
                {
                    var design = catalog.Get(room.DefinitionId).Local!;
                    Check(design.OriginId == city.Id && !design.IsNew, design.Name + " is outside the starter set.");
                    Check(design.Role != "Office" || room.Floor == 8, "Office floor " + design.Name);
                    Check(design.Role != "Shop" || room.Floor == 7, "Shopping floor " + design.Name);
                    Check(game.IsAccessible(room.Id) && game.IsAccessible(room.Id, service: true) &&
                        game.HasUtilities(room.Id), "Missing connection for " + design.Name);
                    Check(game.OperationFor(room.Id) is { Open: true } op && op.Staff >= rules.For(design.Id)!.Staff &&
                        op.PriceMinor == design.PriceMinor, "Operating defaults for " + design.Name);
                }
            }
        }));
        cases.Add(("Local towers: a visiting design survives an active furnished save", () =>
        {
            var game = LocalTowerScenario.Furnished(catalog, rules, locations, "tokyo", "transit");
            string id = LocalRoomCatalog.ForLocation("tokyo").First(room => room.OriginId == "osaka" && room.Role == "Office").Id;
            var result = game.BuildRoom(id, 34, 8);
            Check(result.Success, result.Message);
            game.Advance(600);
            var saved = game.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, saved);
            var office = loaded.World.Rooms.Single(room => room.Id == result.EntityId);
            Check(loaded.LocationId == "tokyo" && loaded.SiteId == "transit" && office.DefinitionId == id &&
                catalog.Get(office.DefinitionId).Local?.OriginId == "osaka", "Lost the visiting design.");
            Check(loaded.Serialize() == saved, "Active furnished save changed on reload.");
        }));
        cases.Add(("Local towers: cleaning and utilities support a full day in Tokyo", () =>
        {
            var game = LocalTowerScenario.Furnished(catalog, rules, locations);
            var local = game.World.Rooms.Where(room => catalog.Get(room.DefinitionId).Local != null)
                .Select(room => room.Id).ToHashSet();
            for (int hour = 0; hour < 24; hour++)
            {
                game.Advance(3600);
                Check(local.All(game.HasUtilities), "Local room lost utilities at " + game.ClockText);
                Check(local.All(id => game.OperationFor(id)!.Cleanliness >= 35),
                    "Cleaning backlog closed a room at " + game.ClockText);
            }
            Check(game.ServiceTasks.Any(task => local.Contains(task.RoomId) && task.Status == ServiceTaskStatus.Completed &&
                task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance), "No completed cleaning.");
            Check(game.CompletedTrips > 0, "No guests or employees traveled.");
            var saved = game.Serialize();
            Check(GameSession.Deserialize(catalog, rules, locations, saved).Serialize() == saved,
                "Furnished save changed after a full day.");
        }));
    }

    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }
}
