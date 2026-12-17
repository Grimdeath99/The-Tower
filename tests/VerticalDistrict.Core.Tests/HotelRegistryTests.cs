namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void HotelRoster()
    {
        // Keep the intended booking products independent of translations and the design plans.
        (string Key, int Surfaces, int Guests)[] rooms =
        [
            ("compact-single",1,1), ("economy-double",1,2), ("standard-double",1,2), ("standard-twin",2,2),
            ("business-single",1,1), ("step-free-double",1,2), ("triple-room",3,3), ("group-bunk-room",6,6),
            ("family-room",3,4), ("extended-stay-studio",1,2), ("business-king",1,2), ("quiet-garden-room",1,2),
            ("connecting-family-room",4,5), ("deluxe-king",1,2), ("panorama-king",1,2), ("executive-club-room",1,2),
            ("junior-suite",1,2), ("one-bedroom-suite",2,3), ("family-suite",5,6), ("executive-suite",2,3),
            ("spa-suite",1,2), ("duplex-suite",3,4), ("presidential-suite",4,6), ("seven-star-sky-suite",2,4)
        ];
        string[] services = ["reception", "housekeeping", "luggage", "laundry", "concierge", "breakfast", "pantry", "lounge"];
        var ids = rooms.Select(r => r.Key).Concat(services).Select(key => "hotel-" + key).ToHashSet();
        Equal(32, HotelCatalog.All.Count, "Hotel design count");
        True(ids.SetEquals(HotelCatalog.All.Select(d => d.Id)), "Unrecognized or missing hotel ID");
        Equal(32, _catalog.Definitions.Count(d => ids.Contains(d.Id)), "Every hotel design registered once");
        Equal(16, HotelCatalog.All.Count(h => h.Group == "Guest Rooms"), "Guest room designs");
        Equal(8, HotelCatalog.All.Count(h => h.IsSuite), "Suite designs");
        Equal(8, HotelCatalog.All.Count(h => h.IsService), "Hotel services");
        Equal("Hotel", _catalog.Get("hotel-room").Operations.Model, "Original hotel still supported");
        True(HotelCatalog.Find("hotel-room") == null, "Legacy hotel duplicated in expansion");
        foreach (var (key, surfaces, guests) in rooms)
        {
            var h = HotelCatalog.Find("hotel-" + key)!;
            var def = _catalog.Get(h.Id);
            Equal("Hotel", def.Operations.Model, h.Id);
            Equal(guests, def.Operations.Capacity, h.Id + " registered capacity");
            Equal(guests, h.Guests, h.Id + " party limit");
            Equal(surfaces, h.BedCount, h.Id + " separate beds");
            var rows = h.LevelsBottomFirst;
            rows[0] = "";
            True(h.LevelsBottomFirst[0].Length > 0, "Room plans must be immutable");
        }
        foreach (string key in services)
        {
            var h = HotelCatalog.Find("hotel-" + key)!;
            var def = _catalog.Get(h.Id);
            True(h.IsService && h.BedCount == 0 && h.Guests == 0 && h.PriceMinor == 0 &&
                h.Staff > 0 && h.Staff == def.Operations.StaffRequired && h.Capacity == def.Operations.Capacity &&
                def.Operations.Model != "Hotel", "Service listed as a guest room or unstaffed " + h.Id);
        }
    }

    private static void HotelBalance()
    {
        foreach (var h in HotelCatalog.All)
        {
            var def = _catalog.Get(h.Id);
            // The original Twin retains its launch prices, like the existing Double.
            bool original = h.Id is "hotel-standard-double" or "hotel-standard-twin";
            Equal(original ? 2_000_000L : 20_000L * h.Build, def.CostMinor, h.Id + " build");
            Equal(original ? 3_500L : 35L * h.Upkeep, def.Operations.DailyUpkeepMinor, h.Id + " upkeep");
            Equal(original ? 20_000L : 200L * h.Night, h.PriceMinor, h.Id + " nightly");
            Equal(h.Rank, def.MinimumRank, h.Id + " unlock");
        }
        var single = HotelCatalog.Find("hotel-compact-single")!;
        var standard = HotelCatalog.Find("hotel-standard-double")!;
        True(2 * single.Width <= standard.Width, "Two singles need to fit one Double frontage");
        Equal(23_600L, 2 * single.PriceMinor, "Two independent single listings");
        Equal(30, 2 * single.CleanMinutes, "Two single turnovers");
        Equal(25, standard.CleanMinutes, "Standard Double reset");
        Equal(87_000L, 3 * HotelCatalog.Find("hotel-family-room")!.PriceMinor, "One three-night family rate");
    }

    private static void HotelConstruction()
    {
        foreach (var h in HotelCatalog.All)
        {
            int x = 7;
            var test = World(rank: h.Rank);
            long slab = h.Height == 2 ? test.QuoteFloorSpan(1, x, x + h.Width).Check.CostMinor : 0;
            if (h.Rank > 1)
            {
                var locked = World(rank: h.Rank - 1);
                if (h.Height == 2) Succeeds(locked.BuildFloorSpan(1, x, x + h.Width));
                Fails(locked.ValidateRoom(h.Id, x, 0), h.Id + " rank preview");
                RejectedUnchanged(locked, () => locked.BuildRoom(h.Id, x, 0), h.Id + " locked");
            }
            var tower = World(h.CostMinor + slab - 1, h.Rank);
            if (h.Height == 2) Succeeds(tower.BuildFloorSpan(1, x, x + h.Width));
            Fails(tower.ValidateRoom(h.Id, x, 0), h.Id + " unaffordable preview");
            RejectedUnchanged(tower, () => tower.BuildRoom(h.Id, x, 0), h.Id + " short one cent");
            Succeeds(tower.ApplyOperatingTransaction(1, 0, "Operations", null, "Income"));
            string before = Snapshot(tower);
            Equal(h.CostMinor, Succeeds(tower.ValidateRoom(h.Id, x, 0)).CostMinor, h.Id + " quote");
            Equal(before, Snapshot(tower), h.Id + " quote purity");
            long id = Succeeds(tower.BuildRoom(h.Id, x, 0)).EntityId!.Value;
            Equal(0L, tower.CashMinor, h.Id + " exact budget");
            Equal(-h.CostMinor, tower.Ledger.Single(e => e.Category == "Construction.Room").AmountMinor, h.Id);
            Equal(id, tower.Rooms.Single().Id, h.Id + " single placement");
            var copy = ConstructionWorld.FromSnapshot(_catalog, tower.CaptureSnapshot());
            Equal(Snapshot(tower), Snapshot(copy), h.Id + " saved footprint");
            Succeeds(copy.DemolishRoom(id));
            Equal(h.CostMinor / 2, copy.CashMinor, h.Id + " single salvage");
            RejectedUnchanged(copy, () => copy.DemolishRoom(id), h.Id + " duplicate salvage");
        }
    }

    private static void HotelVolumes()
    {
        var tall = HotelCatalog.All.Where(d => d.Height == 2).ToArray();
        Equal(3, tall.Length, "Two-floor suites");
        foreach (var h in tall)
        {
            var world = World(rank: 7);
            int x = world.SiteWidth - h.Width;
            void Reject(int floor)
            {
                Fails(world.ValidateRoom(h.Id, x, floor), h.Id + " invalid preview");
                RejectedUnchanged(world, () => world.BuildRoom(h.Id, x, floor), h.Id + " invalid footprint");
            }
            Reject(ConstructionWorld.MaxFloor);
            Succeeds(world.BuildFloorSpan(1, x, world.SiteWidth - 1));
            Reject(0);
            Succeeds(world.BuildFloorSpan(1, world.SiteWidth - 1, world.SiteWidth));
            long obstruction = Succeeds(world.BuildRoom("hotel-compact-single", world.SiteWidth - 1, 1)).EntityId!.Value;
            Reject(0);
            Succeeds(world.DemolishRoom(obstruction));
            Succeeds(world.BuildRoom(h.Id, x, 0));
            for (int level = 0; level <= 1; level++)
                for (int i = x; i < world.SiteWidth; i++)
                    Fails(world.ValidateRoom("hotel-compact-single", i, level), h.Id + " occupied bay");
        }
    }

    private static void HotelSkyGallery()
    {
        const string id = "hotel-seven-star-sky-suite";
        Equal(id, HotelCatalog.Sky, "Sky Suite ID");
        Equal(7, _catalog.Get(id).MinimumRank, "Sky Suite final rank");
        var tower = World(rank: 7);
        Succeeds(tower.BuildFloorSpan(1, 8, 24));
        long first = Succeeds(tower.BuildRoom(id, 8, 0)).EntityId!.Value;
        Succeeds(tower.BuildRoom(id, 18, 0));
        var left = ConstructionWorld.SpanMask(9, 11);
        var right = ConstructionWorld.SpanMask(19, 21);
        Equal(left | right, tower.SuiteVoidMask(1), "Independent upper salon openings");
        Equal(0, ConstructionWorld.BayCount(tower.SuiteVoidMask(0)), "Entrance level has no void");
        var restored = ConstructionWorld.FromSnapshot(_catalog, tower.CaptureSnapshot());
        Equal(left | right, restored.SuiteVoidMask(1), "Gallery openings survive reload");
        Succeeds(restored.DemolishRoom(first));
        Equal(right, restored.SuiteVoidMask(1), "Only the demolished opening closes");
        Succeeds(restored.BuildRoom("hotel-compact-single", 9, 1));
    }
}
