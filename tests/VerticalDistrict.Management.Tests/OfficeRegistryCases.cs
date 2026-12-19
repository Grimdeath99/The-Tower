using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void OfficeInventory()
    {
        Check(OfficeCatalog.Rooms.Count == 24 && Catalog.Definitions.Count(d => d.Office != null) == 24
            && OfficeCatalog.Rooms.Sum(d => d.Capacity) == 1560 && Catalog.Get("office").Office == null,
            "The original office must remain separate from all 24 new businesses.");
        Check(OfficeCatalog.Groups.SequenceEqual(["Large", "Duplex", "Corporate", "Headquarters"])
            && OfficeCatalog.Groups.All(g => OfficeCatalog.Rooms.Count(d => d.Group == g) == 6),
            "Each office filter should show six distinct designs.");
        foreach (var d in OfficeCatalog.Rooms)
        {
            var f = Catalog.Get(d.Id);
            var rule = Rules.For(d.Id)!;
            Check(f.Office == d && OfficeCatalog.ResolvePackId(d.PackId) == d.Id
                && OfficeCatalog.ResolvePackId(d.PackId.Replace('_', '-')) == d.Id
                && f.Height == d.Height && f.Width == d.Width && f.CostMinor == d.CostMinor
                && f.MinimumRank == d.Rank && f.Operations.DailyUpkeepMinor == rule.UpkeepMinor
                && rule is { Model: "Office", Staff: 0, StaffSalaryMinor: 0 }
                && rule.UpkeepMinor == d.UpkeepMinor && rule.PriceMinor == d.PriceMinor
                && rule.Capacity == d.Capacity && rule.OpenHour == d.OpenHour && rule.CloseHour == d.CloseHour,
                $"Mismatched office metadata for {d.Id}.");
            for (int day = 1; day <= 14; day++)
                Check(d.WorksOn(day) == ((day - 1) % 7 < d.WorkDays), $"Day {day} schedule drift in {d.Id}.");
            var profile = RoomVisualProfile.For(d.Id);
            for (int present = 0; present <= d.Capacity; present++)
            {
                var state = present == 0 ? RoomVisualState.Quiet
                    : present * 4 >= d.Capacity * 3 ? RoomVisualState.Busy : RoomVisualState.SomePeople;
                foreach (bool previous in new[] { false, true })
                    Check(profile.ResolveActivity(present, 0, d.Capacity, 0, 0, 0, previous) == state,
                        $"{d.Id} displayed the wrong attendance at {present} employees.");
            }
        }
        Check(OfficeCatalog.Find("office-open-plan") is { CostMinor: 320000, PriceMinor: 16200,
            TermDays: 7, SearchHours: 4, Capacity: 12, WorkDays: 5 }, "Open-plan offer changed.");
        Check(OfficeCatalog.Find("office-global-hq") is { Width: 24, Height: 5, Capacity: 190,
            PriceMinor: 553000, UpkeepMinor: 199000, Rank: 7 }, "International Headquarters offer changed.");
    }

    private static void OfficeSites()
    {
        foreach (var location in Locations.Locations)
        foreach (var site in location.Sites)
        {
            var game = new GameSession(Catalog, Rules, Locations, location.Id, site.Id);
            Check(!game.ValidateRoom("office-open-plan", 8, 0).Success, "Office bypassed lobby access.");
            Succeed(game.BuildLobby(0, 0, 4, 1));
            for (int i = 1; i <= 4; i++)
            {
                Succeed(game.BuildFloorSpan(i, 0, 32));
                Succeed(game.Transport.BuildStair(i - 1, 5, Rules.StairCostMinor));
            }
            foreach (int rank in new[] { 1, 5, 6, 7 })
            {
                if (rank != 1) Succeed(game.World.PromoteRank(rank));
                foreach (var d in OfficeCatalog.Rooms)
                {
                    var quote = game.ValidateRoom(d.Id, 8, 0);
                    Check(quote.Success == (rank >= d.Rank), $"{location.Id}/{site.Id}, rank {rank}, {d.Id}: {quote.Message}");
                }
            }
        }
        var limited = NewGame();
        Build(limited, "lobby", 0, 0);
        for (int n = 1; n < limited.UtilityCapacity; n++) Build(limited, "public-restroom", 6 + n * 2, 0);
        Check(!limited.ValidateRoom("office-open-plan", 48, 0).Success, "Office bypassed utility capacity.");
        Build(limited, "utility-room", 40, 0);
        Succeed(limited.ValidateRoom("office-open-plan", 48, 0));
    }

    private static void OfficePlacement()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 4, 1));
        const string suite = "office-legal-duplex";
        void Reject(string reason)
        {
            var before = game.Serialize();
            var preview = game.ValidateRoom(suite, 8, 0);
            var build = game.BuildRoom(suite, 8, 0);
            Check(!preview.Success && !build.Success && preview.Message == build.Message
                && preview.Message.Contains(reason) && before == game.Serialize(),
                $"Placement should reject '{reason}' atomically, got '{preview.Message}'.");
        }
        Succeed(game.BuildFloorSpan(1, 0, 16));
        Reject("Floor 1, bay 17");
        Succeed(game.BuildFloorSpan(1, 16, 32));
        Succeed(game.BuildFloorSpan(2, 0, 32));
        Reject("Floor 1, bay 9");
        Succeed(game.Transport.BuildEscalator(0, 6, 1, Rules.EscalatorCostMinor));
        Succeed(game.ValidateRoom(suite, 8, 0));
        Succeed(game.Transport.BuildStair(0, 2, Rules.StairCostMinor));
        var later = Build(game, "office", 15, 1);
        var earlier = Build(game, "office", 9, 1);
        Reject("Floor 1, bay 10");
        Succeed(game.DemolishRoom(earlier));
        Succeed(game.Transport.BuildStair(1, 10, Rules.StairCostMinor));
        Reject("Floor 1, bay 16"); // The stair at bay 11 is compatible. The other office still blocks the suite.
        Succeed(game.DemolishRoom(later));
        var id = Build(game, suite, 8, 0);
        Check(game.PresentationFor(id).State == RoomVisualState.Construction, "No office construction state.");
        Succeed(game.SetOpen(id, false));
        game.Advance(60);
        Check(game.PresentationFor(id).State == RoomVisualState.Vacant, "A closed empty shell must show vacancy.");
        Succeed(game.SetOpen(id, true));
        Check(game.ManagementDirectory(new("Tenants", Floor: 1)).Rows.Single() is { TenantId: null, State: "Vacant" }
            && game.ManagementDirectory(new("Tenants", "1F")).Rows.Single().RoomId == id,
            "Upper floor search lost the vacant suite.");
        Succeed(game.Transport.BuildEscalator(1, 14, 1, Rules.EscalatorCostMinor));
        Succeed(game.Transport.InstallBank(new(1, 18, 1, 2, [1, 2]), Rules.ElevatorCostMinor));
        var snapshot = game.Serialize();
        Check(!game.Transport.BuildStair(1, 14, Rules.StairCostMinor).Success
            && !game.Transport.BuildEscalator(1, 11, 1, Rules.EscalatorCostMinor).Success
            && !game.Transport.InstallBank(new(2, 10, 1, 2, [1, 2]), Rules.ElevatorCostMinor).Success
            && game.Serialize() == snapshot, "Sharing a room bypassed installation spacing or double-charged construction.");
        Succeed(game.Transport.RemoveStair(0, 2));
        Check(game.IsAccessible(id), "The remaining escalator did not keep the upper office accessible.");
        Succeed(game.Transport.RemoveStair(0, 6));
        Check(!game.IsAccessible(id) && game.BlockedOfficeFloor(id) == 1
            && game.PresentationFor(id).ClosureReason.Contains("Floor 1")
            && game.DiagnoseRoomAccess(id).Status != RouteStatus.Reachable
            && game.ManagedRoom(id)!.Issue.Contains("Floor 1"), "A disconnected upper level appeared accessible.");
        Check(Restore(game).Serialize() == game.Serialize(), "An existing blocked office failed to load.");
        Succeed(game.Transport.BuildStair(0, 2, Rules.StairCostMinor));
        Check(game.IsAccessible(id) && game.BlockedOfficeFloor(id) == null, "Repaired route remained blocked.");
        Succeed(game.DemolishRoom(id));
        Succeed(game.ValidateRoom(suite, 8, 0));
        var first = Build(game, "office-open-plan", 8, 1);
        var second = Build(game, "office-open-plan", 20, 1);
        Succeed(game.Transport.BuildStair(1, 20, Rules.StairCostMinor));
        Check(game.IsAccessible(first) && game.IsAccessible(second) && Restore(game).Serialize() == game.Serialize(),
            "Single-level offices lost access or changed on reload when shared with transport.");
    }

    private static void OfficeThroughRoutes()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 4, 1));
        for (int level = 1; level <= 5; level++)
        {
            Succeed(game.BuildFloorSpan(level, 0, 32));
            Succeed(game.Transport.BuildStair(level - 1, 12, Rules.StairCostMinor));
        }
        const string hq = "office-global-hq";
        Succeed(game.ValidateRoom(hq, 8, 1));
        var id = Build(game, hq, 8, 1);
        Check(game.IsAccessible(id), "The staircase within the HQ should reach all five doors.");
        for (int lower = 0; lower < 5; lower++) Succeed(game.Transport.RemoveStair(lower, 12));
        Check(game.BlockedOfficeFloor(id) == 1, "The suite itself created a public route.");

        Succeed(game.Transport.InstallBank(new(1, 12, 0, 1, [0, 1]), Rules.ElevatorCostMinor));
        var draft = game.Transport.GetResizeDefinition(1, 0, 5)!;
        Check(draft.Landings!.SequenceEqual([0, 1, 2, 3, 4, 5]), "The extended shaft skipped an occupied floor.");
        Succeed(game.Transport.ResizeBank(1, 0, 5, 100));
        Succeed(game.Transport.ConfigureBank(draft with { Stops = [0, 1, 2, 4, 5] }));
        Check(game.BlockedOfficeFloor(id) == 3 && game.Transport.CanReach(0, 0, 5, 8),
            "An express shaft should pass a disabled landing without opening its door.");
        Succeed(game.Transport.ConfigureBank(draft with { Stops = [0, 1, 2, 3, 4, 5] }));
        var saved = game.Serialize();
        game = Restore(game);
        Check(saved == game.Serialize() && game.IsAccessible(id), "A stop or door changed after reloading the HQ.");

        Succeed(game.Transport.RemoveBank(1));
        for (int lower = 0; lower < 5; lower++)
            Succeed(game.Transport.BuildEscalator(lower, 12, 1, Rules.EscalatorCostMinor));
        Check(game.Transport.CanReach(0, 0, 5, 8) && game.Transport.CanReach(5, 8, 0, 0) &&
            game.IsAccessible(id) && game.Operations.Count(op => op.RoomId == id) == 1,
            "One stack of paired escalators must serve every door in both directions.");
        Succeed(game.DemolishRoom(id));
        Check(game.Transport.CanReach(0, 0, 5, 8) && game.Transport.CanReach(5, 8, 0, 0),
            "Removing the suite severed the independent escalators.");
    }

    private static void OfficeTowerCap()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 4, 1));
        // G is physical level 1. Internally the highest five levels are 245..249.
        for (int i = 1; i <= 249; i++) Succeed(game.BuildFloorSpan(i, 0, 32));
        Succeed(game.Transport.InstallBank(new(1, 5, 0, 249, [0, 245, 246, 247, 248, 249]), Rules.ElevatorCostMinor));
        const string hq = "office-global-hq";
        var obstacle = Build(game, "office", 16, 247);
        var before = game.Serialize();
        Check(!game.BuildRoom(hq, 8, 246).Success && !game.BuildRoom(hq, 8, 245).Success
            && before == game.Serialize(), "Over-height or middle-floor conflict charged money.");
        Succeed(game.DemolishRoom(obstacle));
        var cash = game.World.CashMinor;
        var count = game.World.Ledger.Count;
        var id = Build(game, hq, 8, 245);
        Check(game.World.CashMinor == cash - Catalog.Get(hq).CostMinor && game.World.Ledger.Count == count + 1
            && game.Operations.Count(op => op.RoomId == id) == 1 && game.IsAccessible(id)
            && game.ManagementDirectory(new("Tenants", Floor: 249)).Rows.Single().RoomId == id,
            "The headquarters needs one public door on each floor, one operation and one price.");
        for (int level = 245; level <= 249; level++)
            for (int x = 8; x < 32; x++)
                Check(!game.World.ValidateRoom("public-restroom", x, level).Success, $"Missing HQ bay {x} on {level}.");
    }
}
