using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterDirectoryCases(Action<string,Action> test)
    {
        test("Manage directory: search and exclusive counts cover every real room in the selected scope", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            var report = game.ManagementDirectory(new());
            Check(report.AllCount == game.World.Rooms.Count && report.Rows.Length == report.AllCount &&
                report.Categories.Values.Sum() == report.AllCount && report.Rows.Select(r => r.Key).Distinct().Count() == report.AllCount,
                "The directory omitted or double-counted a room.");
            Check(report.Categories["Shops"] == 1 && report.Categories["Housing"] == 2 &&
                report.Categories["Hotels"] == 2 && report.Categories["Food & Drink"] == 1,
                "Content-based room categories do not reconcile.");
            var upper = game.ManagementDirectory(new(Floor: 2, Status: "Vacant", Category: "Hotels"));
            Check(upper.AllCount == 3 && upper.Categories["Hotels"] == 2 && upper.Categories["Offices"] == 1 &&
                upper.Rows.Length == 2 && upper.Rows.All(r => r.Model == "Hotel"), "Search hierarchy changed a category count.");
            var shop = report.Rows.Single(r => r.Model == "Shop");
            foreach (var query in new[] { "Convenience Store", "corner SHOP", "corner store", shop.Address, $"#{shop.RoomId}", "Shopping" })
                Check(game.ManagementDirectory(new(Search: query)).Rows.Single().RoomId == shop.RoomId,
                    $"Search did not match the existing shop via {query}.");
            var empty = game.ManagementDirectory(new(Search: "absent-company-name", Category: "Housing"));
            Check(empty.Rows.Length == 0 && empty.AllCount == 0 && empty.Categories["Housing"] == 0,
                "A zero-match filter returned a misleading count.");
            Check(game.ManagementDirectory(new(Mode: "Tenants")).AllCount == 0, "Empty rentals counted as tenants.");
        });

        test("Manage directory: an office lease has one stable row through absence, filter changes and reload", () =>
        {
            var (game, room) = TenantTower("office");
            var vacant = game.ManagementDirectory(new(Status: "Vacant")).Rows.Single();
            Check(vacant.RoomId == room && vacant.TenantId == null, "Vacant unit did not appear before move-in.");
            Until(game, () => game.World.Ledger.Any(e => e.Category == "Lease.Office"),7200,"Office never collected rent.");
            var contract = game.TenantFor(room)!;
            var saved = game.Serialize();
            var view = game.ManagementDirectory(new("Tenants", "named company"), t =>
            {
                t.MemberIds[0] = -1;
                return $"Named Company {t.Id}";
            });
            var row = view.Rows.Single();
            Check(row.Key == $"tenant:{contract.Id}" && row.RoomId == room && row.State == "Leased" &&
                row.TenantId == contract.Id && contract.MemberIds.Length > 1, "Workers became separate leases.");
            Check(game.ManagementDirectory(new("Staff")).Rows.All(r => r.RoomId != room) &&
                game.ManagementDirectory(new("Operations")).Rows.All(r => r.RoomId != room),
                "Operator controls exposed tenant employees.");
            Check(game.ManagedRoom(room)!.Key == vacant.Key && game.Serialize() == saved,
                "Directory lookup or tenant name callback mutated the live session.");
            Until(game, () => game.Hour >= 19 && game.Occupancy(room) == 0,12 * 3600,"Office did not close at night.");
            var restored = Restore(game);
            Check(restored.ManagementDirectory(new("Tenants", Sort:"-Floor")).Rows.Single().Key == row.Key &&
                restored.ManagedRoom(room)!.TenantId == contract.Id &&
                restored.World.Ledger.Count(e => e.Category == "Lease.Office") == 1,
                "Offsite members lost a lease identity or triggered duplicate rent.");
            Succeed(restored.EndTenancy(room));
            Check(restored.ManagementDirectory(new("Tenants")).AllCount == 0 &&
                restored.ManagedRoom(room)!.State == "Vacant", "Leased room did not become vacant after final departure.");
        });

        test("Manage directory: owner households, reserved rooms and checked-in guests never create leases", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            Until(game, () => game.HotelBookings.Any(b => b.Status == HotelBookingStatus.Reserved),
                14 * 3600, "Hotel did not accept a reservation.");
            var booking = game.HotelBookings.First(b => b.Status == HotelBookingStatus.Reserved);
            Check(game.ManagedRoom(booking.RoomId)!.State == "Reserved","Booking missing from hotel inventory.");
            game.Advance(23 * 3600 - game.ClockOriginSeconds - (int)game.Tick);
            var saved = Restore(game);
            var rooms = saved.ManagementDirectory(new());
            var contracts = saved.ManagementDirectory(new("Tenants"));
            Check(contracts.AllCount == 2 && contracts.Rows.All(r => r.Model is "Home" or "Office"),
                "Owner, guest, or shop operator leaked into the tenant count.");
            var ownership = saved.Ownerships.Single();
            Check(rooms.Rows.Single(r => r.RoomId == ownership.RoomId) is { State:"Owner occupied", TenantId:null } condo &&
                condo.Name.Contains(ownership.OwnerId.ToString()), "Owner identity lost or converted to a lease.");
            Check(rooms.Rows.Count(r => r.Model == "Hotel" && r.State == "Occupied") == 2 &&
                saved.ManagementDirectory(new("Operations",Category:"Hotels")).Rows.Length == 2,
                "A checked-in guest was lost or added another facility on reload.");
        });

        test("Manage directory: closing a pending condo sale keeps the departing household out of vacant inventory", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            game.Advance(18 * 3600 - game.ClockOriginSeconds);
            var ownership = game.Ownerships.Single();
            Check(game.ManagedRoom(ownership.RoomId)!.State == "Pending sale", "Prospective buyers were recorded as owners.");
            Succeed(game.SetOpen(ownership.RoomId, false));
            Check(game.ManagedRoom(ownership.RoomId)!.State == "Leaving", "Cancelled buyers vanished before reaching the exit.");
            Until(game, () => !game.People.Any(p => ownership.ResidentIds.Contains(p.Id)), 3600, "Cancelled buyers stayed inside.");
            Check(game.ManagedRoom(ownership.RoomId)!.State == "Unavailable", "A closed condo was shown as sale-ready.");
            Succeed(game.SetOpen(ownership.RoomId, true));
            Check(game.ManagedRoom(ownership.RoomId)!.State == "Vacant", "Reopened and empty condo missing from inventory.");
        });

        test("Manage directory: staff and operating filters follow validated manager commands", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            var shop = game.ManagementDirectory(new("Operations",Category:"Shops")).Rows.Single();
            int minimum = game.Rules.For("shop")!.Staff;
            Succeed(game.SetStaff(shop.RoomId,0));
            var staff = game.ManagementDirectory(new("Staff",Status:"Understaffed")).Rows.Single();
            Check(staff.RoomId == shop.RoomId && staff.Open && staff.Severity > 0 &&
                game.ManagementDirectory(new("Operations",Status:"Blocked")).Rows.Any(r => r.Key == shop.Key),
                "Staff shortage did not affect the operator and workplace projections.");
            Succeed(game.SetStaff(shop.RoomId,minimum)); Succeed(game.SetOpen(shop.RoomId,false));
            Check(game.ManagementDirectory(new("Operations",Status:"Closed")).Rows.Single().RoomId == shop.RoomId &&
                !game.ManagedRoom(shop.RoomId)!.Open,"Manager closure was confused with posted opening hours.");
            Succeed(game.SetOpen(shop.RoomId,true));
            Check(game.ManagementDirectory(new("Operations",Status:"Closed")).Rows.Length == 0,
                "Reopened room remained closed without advancing time.");
        });

        test("Manage directory: a blocked maintenance job remains inspectable on the room and disappears at completion", () =>
        {
            var (game, office, _) = ServiceFixture(elevator:false);
            Until(game, () => game.ServiceTaskForRoom(office)?.Status == ServiceTaskStatus.Blocked,
                1200, "No blocked service job.");
            var task = game.ServiceTaskForRoom(office)!;
            var blockedJobs = game.ManagementDirectory(new("Tasks",Status:"Blocked"));
            var blocked = blockedJobs.Rows.Single(r => r.RoomId == office);
            Check(blockedJobs.Rows.Length == game.ServiceTasks.Count(t => t.Status == ServiceTaskStatus.Blocked),
                "A blocked task filter merged independent jobs.");
            var health = game.ManagementDirectory(new("Health",Status:"Under maintenance", Sort:"Issues")).Rows.Single(r => r.RoomId == office);
            Check(blocked.Key == $"task:{task.Id}" && blocked.Issue.Contains(task.Reason) && blocked.RoomId == office &&
                health.Task == task && health.Severity > 0,"Task, evidence and destination diverged.");
            var resumed = Restore(game);
            Succeed(resumed.Transport.InstallBank(new BankDefinition(1,27,0,1,[0,1],ServiceOnly:true),Rules.ElevatorCostMinor));
            Until(resumed, () => resumed.ServiceTaskForRoom(office)?.Status == ServiceTaskStatus.InProgress,
                3600, "No worker started the original job.");
            var working = resumed.ManagementDirectory(new("Tasks")).Rows.Single(r => r.Key == blocked.Key);
            Check(working.Task!.WorkerPersonId.HasValue && working.State == "In progress","Worker or status lost on dispatch.");
            Until(resumed, () => resumed.ServiceTaskForRoom(office) == null,3600,"Work failed to finish.");
            Check(resumed.ManagementDirectory(new("Tasks")).Rows.All(r => r.Key != blocked.Key),
                "The task directory retained a completed job as open.");
        });

        test("Manage directory: room reports isolate original postings and expose a detached pending invoice", () =>
        {
            var game = NewGame(2);
            Build(game, "lobby", 0, 0);
            long storefront = Build(game, "shop", 6, 0);
            long neighbor = Build(game, "shop", 14, 0);
            game.Advance(86400 - game.ClockOriginSeconds);
            var view = game.ReadAnalytics(new(Floor: 0, Days: 1),financeRoomId: storefront);
            var floor = game.ReadAnalytics(new(Floor: 0, Days: 1));
            var postings = floor.Finance.Transactions.Where(t => t.RoomId == storefront).ToArray();
            Check(postings.Any(t => t.Entry.Category == "Sales.Shop") &&
                floor.Finance.Transactions.Any(t => t.RoomId == neighbor && t.Entry.Category == "Sales.Shop") &&
                postings.SequenceEqual(view.Finance.Transactions), "A room report included a neighbor or lost real transactions.");
            Check(view.Finance.OperatingRevenueMinor < floor.Finance.OperatingRevenueMinor &&
                view.Finance.NetCashFlowMinor == postings.Sum(t => t.Entry.AmountMinor) &&
                view.Finance.OpeningCashMinor == null && view.Finance.ClosingCashMinor == null &&
                view.Floors.Single().Rooms.Length == floor.Floors.Single().Rooms.Length,
                "Filtering a room leaked tower cash, neighbor income, or changed the floor scope of other charts.");
            Check(game.ReadAnalytics(new(Floor: 1, Days: 1),financeRoomId: storefront).Finance.Transactions.Count == 0,
                "The room filter overrode the selected floor.");

            // Hold the normal midnight batch using a checked overflow, as in the failed invoice scenario.
            var pending = NewGame();
            Build(pending, "lobby", 0, 0);
            Build(pending, "studio", 6, 0);
            long cafe = Build(pending, "cafe", 10, 0);
            Succeed(pending.SetOpen(cafe, false));
            pending.Advance((int)(pending.Billing.NextDueTick - pending.Tick - 1));
            long deposit = long.MaxValue - pending.World.CashMinor;
            Succeed(pending.World.ApplyOperatingTransaction(deposit,pending.Tick,"Fixture.Cash",null,"Defer settlement."));
            pending.Step();
            Succeed(pending.World.ApplyOperatingTransaction(-deposit,pending.Tick,"Fixture.Cash",null,"Allow settlement."));
            var batch = pending.PendingBills.Single();
            var wage = batch.Obligations.Single(b => b.RoomId == cafe && b.Category == "Operations.Wages");
            Array.Clear(batch.Obligations);
            Check(pending.PendingBills.Single().Obligations.Contains(wage) &&
                !pending.ReadAnalytics(new(Floor: 0),financeRoomId: cafe).Finance.Available,
                "The pending view changed a live bill or treated a failed settlement as paid.");
            var resumed = Restore(pending);
            Check(resumed.PendingBills.Single().Obligations.Contains(wage), "Reload lost the original wage obligation.");
            resumed.Step();
            var report = resumed.ReadAnalytics(new(Floor: 0, Days: 1),financeRoomId: cafe);
            Check(resumed.PendingBills.Count == 0 && report.Finance.Transactions.Single(t =>
                t.Entry.Category == wage.Category).Entry.AmountMinor == wage.AmountMinor,
                "Retry changed or duplicated the pending room charge.");
        });

        test("Manage directory: changing addresses and replacing a room do not redirect selection", () =>
        {
            var game = NewGame(2);
            Build(game,"lobby",0,0);
            long original = Build(game,"shop",14,0);
            var selected = game.ManagedRoom(original)!;
            Build(game,"shop",6,0);
            var moved = game.ManagedRoom(original)!;
            Check(moved.Key == selected.Key && moved.Address != selected.Address,"Room key followed the address.");
            Succeed(game.DemolishRoom(original,game.QuoteDemolition(original)));
            long replacement = Build(game,"shop",14,0);
            Check(game.ManagedRoom(original) == null && game.ManagedRoom(replacement)!.Key != selected.Key,
                "Removed room # was redirected to a successor.");
        });

        test("Manage directory: floor sorting and exact lookups work at the 250-storey cap", () =>
        {
            var game = new GameSession(Catalog,Rules,Locations,sandbox:true);
            Succeed(game.BuildLobby(0,8,16,1));
            foreach (int level in Enumerable.Range(1,249).Concat(Enumerable.Range(-10,10).Reverse()))
            {
                Succeed(game.BuildFloorSpan(level,8,16));
                Build(game,"shop",8,level);
            }
            var before = game.Serialize();
            var descending = game.ManagementDirectory(new(Sort:"Floor"));
            var ascending = game.ManagementDirectory(new(Sort:"-Floor"));
            Check(ascending.AllCount == 260 && descending.Rows.Select(r => r.Floor).SequenceEqual(Enumerable.Range(-10,260).Reverse()) &&
                ascending.Rows.SequenceEqual(descending.Rows.Reverse()),"Physical ordering dropped or reordered a basement.");
            foreach (var token in new[] { "1F-1", "floor 1", "1f", "b1", "G", "B10" })
                Check(game.ManagementDirectory(new(Search: token)).AllCount == 1, $"Floor query '{token}' matched another level.");
            var highest = descending.Rows.First();
            Check(game.ManagedRoom(highest.RoomId) == highest && highest.Address == "249F-1" &&
                ascending.Rows.First().Address == "B10-1" && before == game.Serialize(),
                "Tower size affected identity, address, or simulation state.");
        });
    }
}
