using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

internal static class LocalRoomCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException(detail);
        }
        static long Must(CommandResult result)
        {
            Check(result.Success, result.Message);
            return result.EntityId ?? 0;
        }
        GameSession Load(string saved) => GameSession.Deserialize(catalog, rules, locations, saved);
        GameSession Start(string city, bool sandbox = true)
        {
            var game = new GameSession(catalog, rules, locations, city, sandbox: sandbox);
            Must(game.BuildLobby(0, 0, 6, 1));
            return game;
        }

        cases.Add(("Local rooms: all country and rank gates, immutable origins and original inventory", () =>
        {
            var regions = new Dictionary<string, string[]>
            {
                ["Japan"] = ["tokyo", "osaka"], ["South Korea"] = ["seoul"],
                ["United Arab Emirates"] = ["dubai", "abu-dhabi"],
                ["China"] = ["shanghai", "hong-kong", "beijing"],
                ["United States"] = ["new-york", "las-vegas", "san-francisco", "chicago", "hawaii"]
            };
            var rooms = LocalRoomCatalog.All;
            Check(rooms.Count == 450 && rooms.Count(r => r.IsNew) == 216 && rooms.Count(r => r.Worldwide) == 300 &&
                rooms.Count(r => r.Collection == "Second") == 130 && rooms.Count(r => r.Collection == "Original") == 104 &&
                rooms.Select(d => d.Id).Distinct().Count() == 450 && rooms.Select(d => d.Name).Distinct().Count() == 450 &&
                catalog.Definitions.Count(d => d.Local == null) == 286,
                "Country room inventory changed.");
            foreach (var (country, cities) in regions)
            foreach (var city in cities)
            {
                var collection = LocalRoomCatalog.ForLocation(city).ToArray();
                var own = collection.TakeWhile(d => d.OriginId == city).ToArray();
                var worldwide = LocalRoomCatalog.ImportsFor(city).ToArray();
                Check(collection.Length == 90 && collection.All(r => r.Country == country) &&
                    collection.Count(d => d.Worldwide) == 60 && collection.GroupBy(d => d.Role).Count() == 9 &&
                    collection.GroupBy(d => d.Role).All(g => g.Count() == 10) &&
                    own.Length == (city switch { "shanghai" or "hong-kong" => 27, "beijing" => 36, _ => 90 / cities.Length }) && own.All(r => r.Origin == locations.Get(city).Name) &&
                    own.Count(r => !r.IsNew) == 18 && own.Count(r => r.Collection == "Second") == 10, city);
                Check(worldwide.Length == 240 && worldwide.All(x => x.Country != country && x.Worldwide) &&
                    worldwide.GroupBy(x => x.Country).All(g => g.Count() == 60) &&
                    worldwide.Concat(collection).DistinctBy(x => x.Id).Count() == 330, "Import inventory " + city);
                var sandbox = Start(city);
                var career = Start(city, false);
                var regional = Start(city, false);
                var global = Start(city, false);
                Must(regional.World.PromoteRank(5));
                Must(global.World.PromoteRank(6));
                foreach (var room in rooms)
                {
                    bool home = cities.Contains(room.OriginId);
                    bool eligible = home || room.Worldwide;
                    Check(sandbox.ValidateRoom(room.Id, 10, 0).Success == eligible, city + ": " + room.Id);
                    Check(career.ValidateRoom(room.Id, 10, 0).Success == (home && room.Rank == 1), city + ": " + room.Id);
                    Check(regional.ValidateRoom(room.Id, 10, 0).Success == (home && room.Rank <= 5), city + ": " + room.Id);
                    Check(global.ValidateRoom(room.Id, 10, 0).Success == eligible, city + ": " + room.Id);
                    Check(room.RequiredRank(city) == (home ? room.Rank : 6), room.Id);
                    var d = catalog.Get(room.Id);
                    var b = rules.For(room.Id)!;
                    Check(d.Local == room && d.Width == room.Width && d.Height == 1 && d.CostMinor == room.CostMinor &&
                        b.PriceMinor == room.PriceMinor && b.Capacity == room.Capacity && b.UpkeepMinor == room.UpkeepMinor && d.Operations.DailyUpkeepMinor == b.UpkeepMinor &&
                        GameSession.RequiredRank(d) == room.Rank, room.Name);
                }
                Check(sandbox.ValidateRoom("dock", 10, 0).Success == false, "A central plot inherited dock access.");
            }
            var game = Start("tokyo");
            Must(game.BuildRoom("local-osaka-restaurant-1", 6, 0));
            long cash = game.World.CashMinor;
            Check(!game.BuildRoom("local-seoul-office-6", 12, 0).Success && cash == game.World.CashMinor, "Foreign purchase.");
            var tampered = JsonNode.Parse(game.Serialize())!;
            tampered["locationId"] = "seoul";
            try { Load(tampered.ToJsonString()); throw new Exception("Foreign room survived a city substitution."); }
            catch (SaveValidationException) { }
        }));

        cases.Add(("Worldwide: imports retain origin, prices, upkeep and active sales through midnight and reload", () =>
        {
            var game = Start("tokyo");
            long local = Must(game.BuildRoom("local-osaka-restaurant-1", 6, 0));
            long cafe = Must(game.BuildRoom("local-seoul-cafe-1", 12, 0));
            long newCafe = Must(game.BuildRoom("local-seoul-cafe-9", 18, 0));
            Must(game.BuildRoom("service-room", 24, 0));
            Must(game.SetPrice(cafe, 800));
            game.Advance(6 * 3600);
            var copy = Load(game.Serialize());
            int remaining = 86400 - game.ClockOriginSeconds - 6 * 3600;
            game.Advance(remaining);
            copy.Advance(remaining);
            Check(copy.Serialize() == game.Serialize(), "Import changed on reload.");
            Check(copy.OperationFor(cafe)!.PriceMinor == 800 && copy.OperationFor(newCafe)!.PriceMinor != 800,
                "Distinct café listings were conflated.");
            foreach (var id in new[] { local, cafe, newCafe })
            {
                var design = catalog.Get(copy.World.Rooms.Single(r => r.Id == id).DefinitionId).Local!;
                Check(design.OriginId == (id == local ? "osaka" : "seoul"), "Lost city.");
                Check(copy.World.Ledger.Any(e => e.EntityId == id && e.Category == "Sales.Food"), design.Name);
                Check(copy.World.Ledger.Single(e => e.EntityId == id && e.Category == "Operations.FacilityUpkeep")
                    .AmountMinor == -design.UpkeepMinor, "Daily bill " + design.Name);
            }
        }));

        cases.Add(("Local rooms: minute schedules preserve total demand and peak concentration across midnight", () =>
        {
            foreach (var room in LocalRoomCatalog.All.Where(d => d.HasVisitors))
            {
                int total = 0, peak = 0, openMinutes = 0;
                for (int minute = 0; minute < 1440; minute++)
                {
                    int arrivals = room.ScheduledVisits(minute, 31);
                    if (room.IsOpen(minute)) openMinutes++;
                    else Check(arrivals == 0, "Closed arrival at " + room.Id);
                    if ((minute - room.PeakStart + 1440) % 1440 < (room.PeakEnd - room.PeakStart + 1440) % 1440)
                        peak += arrivals;
                    total += arrivals;
                }
                Check(total == room.Demand && peak == (room.Demand * room.PeakPercent + 50) / 100 && peak * openMinutes > total * ((room.PeakEnd - room.PeakStart + 1440) % 1440),
                    $"Wrong volume or peak in {room.Id}.");
            }
            foreach (var id in new[] { "local-osaka-restaurant-1", "local-seoul-cafe-1", "local-tokyo-restaurant-1" })
            {
                var room = LocalRoomCatalog.Find(id)!;
                int peak = 0;
                for (int day = 1; day <= 100; day++)
                for (int minute = room.PeakStart; minute != room.PeakEnd; minute = (minute + 1) % 1440)
                    peak += room.ScheduledVisits(minute, 31, day);
                Check(peak == room.PeakPercent * room.Demand, "Fractional peak visits drifted " + id);
            }
            var matcha = LocalRoomCatalog.Find("local-tokyo-cafe-1")!;
            Check(!matcha.IsOpen(389) && matcha.IsOpen(390) && !matcha.IsOpen(1260), "Half-hour boundary.");
            var ramen = LocalRoomCatalog.Find("local-tokyo-restaurant-1")!;
            Check(ramen.IsOpen(1439) && ramen.IsOpen(0) && ramen.IsOpen(119) && !ramen.IsOpen(120), "Overnight boundary.");
        }));

        cases.Add(("Local rooms: actual overnight tickets, free public trips and late sales survive a midnight save", () =>
        {
            var game = Start("chicago");
            long show = Must(game.BuildRoom("local-las-vegas-leisure-1", 6, 0));
            long diner = Must(game.BuildRoom("local-las-vegas-restaurant-1", 12, 0));
            long park = Must(game.BuildRoom("local-las-vegas-decor-room-1", 18, 0));
            long desk = Must(game.BuildRoom("local-las-vegas-service-1", 24, 0));
            Must(game.BuildRoom("service-room", 30, 0));
            Check(!game.SetPrice(park, 1).Success && !game.SetPrice(desk, 1).Success, "Public venue accepted a fee.");
            Check(game.RoomEdits(show).Contains(RoomEdit.Price), "No admission price editor.");
            Must(game.SetPrice(show, 800));
            int midnight = 86400 - game.ClockOriginSeconds;
            game.Advance(midnight);
            Check(game.OperatingWarning(show) == "Operating" && game.OperatingWarning(diner) == "Operating",
                "Evening shift closed at midnight.");
            var resumed = Load(game.Serialize());
            game.Advance(3 * 3600);
            resumed.Advance(3 * 3600);
            Check(resumed.Serialize() == game.Serialize(), "Reload changed overnight activity.");
            var tickets = game.World.Ledger.Where(e => e.EntityId == show && e.Category == "Sales.Leisure").ToArray();
            Check(tickets.Any(e => e.TimestampTicks < midnight) && tickets.Any(e => e.TimestampTicks > midnight) &&
                tickets.All(e => e.AmountMinor == 800) && tickets.Select(e => e.Description).Distinct().Count() == tickets.Length,
                "Ticket price, lifetime or uniqueness changed across midnight.");
            Check(game.World.Ledger.Any(e => e.EntityId == diner && e.Category == "Sales.Food" && e.TimestampTicks > midnight),
                "No late restaurant sales.");
            Check(!game.World.Ledger.Any(e => (e.EntityId == park || e.EntityId == desk) && e.AmountMinor > 0), "Free visit billed.");
            Check(game.OperatingWarning(show) == "Outside opening hours", "Show remained open after 03:00.");
        }));

        cases.Add(("Local rooms: signed leases and a two-night booking retain prices through turnover", () =>
        {
            var game = Start("osaka");
            long hotel = Must(game.BuildRoom("local-tokyo-hotel-1", 6, 0));
            long office = Must(game.BuildRoom("local-tokyo-office-2", 12, 0));
            long flat = Must(game.BuildRoom("local-tokyo-residential-1", 20, 0));
            Must(game.BuildRoom("service-room", 25, 0));
            Must(game.ReserveHotel(hotel, 1, 2, 2));
            Must(game.SetPrice(hotel, 50_000));
            game = Load(game.Serialize());
            game.Advance(15 * 3600 - game.ClockOriginSeconds - 1);
            Check(game.HotelBookings.Single().Status == HotelBookingStatus.Scheduled, "Early check-in.");
            game.Advance(3601);
            Check(game.HotelBookingFor(hotel) is { Status: HotelBookingStatus.CheckedIn, ChargedMinor: 0 },
                "Hotel did not check in or charged too early.");
            Check(game.TenantFor(office) is { Kind: "Office", RenewalDay: 15 }, "Large office lease term.");
            Must(game.SetPrice(office, 10_000));
            game.Advance(8 * 3600);
            Check(game.TenantFor(flat) is { Kind: "Home", RenewalDay: 31 }, "Home lease term.");
            Check(game.HotelBookingFor(hotel)?.ChargedMinor == 22_800, "First occupied midnight.");
            game = Load(game.Serialize());
            game.Advance(86400);
            Check(game.HotelBookingFor(hotel)?.ChargedMinor == 45_600, "Second occupied midnight.");
            Check(game.TenantFor(office)?.AgreedRentMinor == 32_500, "Repriced a signed lease.");
            game = Load(game.Serialize());
            game.Advance(11 * 3600);
            Check(game.HotelBookingFor(hotel) == null && game.OperationFor(hotel)!.Dirty, "Checkout at 11:00.");
            game.Advance(2 * 3600);
            Check(!game.OperationFor(hotel)!.Dirty && game.World.Ledger.Count(e => e.EntityId == hotel &&
                e.Category == "Sales.Hotel") == 2, "Cleaning or billing failed.");
            Check(Load(game.Serialize()).Serialize() == game.Serialize(), "Completed nightly receipts changed after loading.");
        }));
    }
}
