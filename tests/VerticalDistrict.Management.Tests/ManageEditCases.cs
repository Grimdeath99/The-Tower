using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterManageEditCases(Action<string, Action> test)
    {
        static RoomEditDraft Draft(GameSession game, long id, RoomEdit edit) =>
            game.PrepareRoomEdit(id,edit) ?? throw new InvalidOperationException($"Missing {edit} for room #{id}");

        test("Manage edits: vacant office, an intervening lease, one rent receipt and a distinct termination", () =>
        {
            var (game, id) = TenantTower("office");
            Check(!game.RoomEdits(id).Contains(RoomEdit.Staff), "Tenant workers were made hireable.");
            var price = game.OperationFor(id)!.PriceMinor - 125;
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Price),price));
            var stale = Draft(game,id,RoomEdit.Price);
            Until(game, () => game.World.Ledger.Any(e => e.Category == "Lease.Office"),7200,"Office never paid");
            var tenant = game.TenantFor(id)!;
            Check(tenant.AgreedRentMinor == price && tenant.MemberIds.Length == 8 &&
                game.World.Ledger.Single(e => e.Category == "Lease.Office").AmountMinor == price,
                "Rent was lost or multiplied by the number of workers.");
            var before = game.Serialize();
            Check(!game.ApplyRoomEdit(stale,price+100).Success && before == game.Serialize(),
                "A vacant-unit edit overwrote a newly occupied office.");
            var renew = Draft(game,id,RoomEdit.Price);
            Succeed(game.ApplyRoomEdit(renew,price+100));
            Check(!game.ApplyRoomEdit(renew,price+200).Success && game.TenantFor(id)!.AgreedRentMinor == price &&
                game.OperationFor(id)!.PriceMinor == price+100, "A repeated rent proposal changed the live deal.");
            game = Restore(game);
            Check(game.OperationFor(id)!.PriceMinor == price+100 && game.TenantFor(id)!.AgreedRentMinor == price,
                "Save/load lost the renewal offer.");
            var leaseEnd = Draft(game,id,RoomEdit.EndLease);
            Succeed(game.ApplyRoomEdit(leaseEnd));
            Check(!game.ApplyRoomEdit(leaseEnd).Success && game.OperationFor(id) is { Open: true } &&
                game.TenantFor(id)!.Status == TenancyStatus.Departing, "Ending a lease bypassed travel or removed its room.");
        });

        test("Manage edits: a rental proposal changes only a renewed household contract and future bills", () =>
        {
            var (game,id) = TenantTower("studio");
            Until(game, () => game.World.Ledger.Any(e => e.Category == "Lease.Home"),18 * 3600,"No first rent");
            var lease = game.TenantFor(id)!;
            var nextPrice = lease.AgreedRentMinor + 500;
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Price),nextPrice));
            game = Restore(game);
            Until(game, () => game.TenantFor(id)?.RenewalDay > lease.RenewalDay,
                Rules.Management.LeaseDays * 86400,"Lease did not renew");
            Check(game.TenantFor(id)?.Id == lease.Id && game.TenantFor(id)?.AgreedRentMinor == nextPrice &&
                game.World.Ledger.Where(e => e.Category == "Lease.Home").All(e => e.AmountMinor == lease.AgreedRentMinor),
                "Old rent was rewritten or the tenant changed.");
            Until(game, () => game.World.Ledger.Any(e => e.Category == "Lease.Home" && e.AmountMinor == nextPrice),
                86400,"New rent was not used for the next eligible bill");
        });

        test("Manage edits: changed selection, cross-save, removal and invalid commands are safe", () =>
        {
            var (game,id) = TenantTower("office");
            var proposal = Draft(game,id,RoomEdit.Price);
            Check(!Restore(game).ApplyRoomEdit(proposal,1234).Success,"Proposal survived a session change.");
            var close = Draft(game,id,RoomEdit.Open);
            Succeed(game.SetOpen(id,false));
            Check(!game.ApplyRoomEdit(close).Success && !game.OperationFor(id)!.Open,"Stale open toggle reopened the office.");
            Check(!game.ApplyRoomEdit(Draft(game,id,RoomEdit.Price),-1).Success, "Negative rent accepted.");
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Price),100_000_001));
            Check(Restore(game).OperationFor(id)!.PriceMinor == 100_000_001, "A custom office price was capped on reload.");
            var old = Draft(game,id,RoomEdit.Price);
            Succeed(game.DemolishRoom(id));
            var replacement = Build(game,"office",0,1);
            var bytes = game.Serialize();
            Check(replacement != id && !game.ApplyRoomEdit(old,500).Success && bytes == game.Serialize(),
                "Removed room form changed the replacement.");
        });

        test("Manage edits: staffing and products persist while accepted food and hotel terms stay fixed", () =>
        {
            var (game,id) = FoodFixture();
            Until(game, () => game.FoodOrders.Any(o => o.Status == FoodOrderStatus.Serving),7200,"No accepted order");
            var order = game.FoodOrders.First(o => o.Status == FoodOrderStatus.Serving);
            var changed = Rules.ProductsFor("Food").First(p => p.Id != order.ProductId);
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Offering),productId:changed.Id));
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Staff),3));
            game = Restore(game);
            Check(game.ProductForRoom(id)?.Id == changed.Id && game.OperationFor(id)!.Staff == 3 &&
                game.FoodOrders.First(o => o.Id == order.Id) == order, "Updated menu or staff changed an old purchase.");
            game.Advance((int)(order.CompletesAt-game.Tick));
            Check(game.World.Ledger.Single(e => e.Category == "Sales.Food").AmountMinor == order.AgreedPriceMinor,
                "Order charged the replacement offering.");
            (game,id) = TenantTower("hotel-room");
            Until(game, () => game.HotelBookingFor(id)?.Status == HotelBookingStatus.Reserved,16*3600,"No hotel booking");
            var booking = game.HotelBookingFor(id)!;
            var close = Draft(game,id,RoomEdit.Open);
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Price),booking.AgreedNightlyPriceMinor+100));
            Until(game, () => game.HotelBookingFor(id)?.Status == HotelBookingStatus.CheckedIn,1200,"Guest did not check in");
            Check(!game.ApplyRoomEdit(close).Success && game.HotelBookingFor(id)!.ChargedMinor ==
                booking.AgreedNightlyPriceMinor*booking.Nights, "Stale closure or rate changed the booked stay.");
        });

        test("Manage edits: owner buyback preserves the settled price and runs only once", () =>
        {
            var (game,id) = TenantTower("condo");
            var old = Draft(game,id,RoomEdit.Price);
            Until(game, () => game.OwnershipFor(id)?.Status == CondoOwnershipStatus.Owned,14*3600,"No owner purchase");
            var owner = game.OwnershipFor(id)!;
            Check(!game.ApplyRoomEdit(old,0).Success && !game.RoomEdits(id).Any(edit =>
                edit is RoomEdit.Price or RoomEdit.EndLease or RoomEdit.Staff or RoomEdit.Open),
                "Owned unit exposed rental or closure controls.");
            var quote = Draft(game,id,RoomEdit.Repurchase);
            var competing = Draft(game,id,RoomEdit.Repurchase);
            var cash = game.World.CashMinor;
            Succeed(game.ApplyRoomEdit(quote));
            Check(!game.ApplyRoomEdit(quote).Success && !game.ApplyRoomEdit(competing).Success &&
                game.World.CashMinor == cash-owner.AgreedPriceMinor && Restore(game).World.Ledger.Count(e =>
                    e.Category == "Condo.Buyback") == 1, "Duplicate or incorrect buyback.");
        });

        test("Manage edits: a blocked request stays one physical job across save, dispatch and completion", () =>
        {
            var game = NewGame(2);
            Succeed(game.World.BuildFloor(1));
            Build(game,"lobby",0,0);
            var room = Build(game,"office",0,1);
            Succeed(game.SetOpen(room,false));
            Until(game, () => game.RoomEdits(room).Contains(RoomEdit.Maintenance),17*3600,"No natural service need");
            var quote = Draft(game,room,RoomEdit.Maintenance);
            var duplicate = Draft(game,room,RoomEdit.Maintenance);
            var before = game.OperationFor(room)!;
            Succeed(game.ApplyRoomEdit(quote));
            var job = game.ServiceTaskForRoom(room)!;
            Check(job.Status == ServiceTaskStatus.Blocked && !game.ApplyRoomEdit(duplicate).Success &&
                !game.RoomEdits(room).Contains(RoomEdit.Maintenance) && game.OperationFor(room) == before,
                "Blocked job duplicated or performed instant repairs.");
            game = Restore(game);
            var depot = Build(game,"service-room",8,0);
            Check(game.RoomEdits(depot).Contains(RoomEdit.Staff) && !game.RoomEdits(depot).Contains(RoomEdit.Price),
                "Depot had fictitious customer controls.");
            Succeed(game.Transport.InstallBank(new BankDefinition(1,27,0,1,[0,1],ServiceOnly:true),Rules.ElevatorCostMinor));
            Until(game, () => game.ServiceTasks.Single(t => t.Id == job.Id).Status == ServiceTaskStatus.Completed,
                3600,"Crew did not complete the original job");
            Check(game.ServiceTasks.Count(t => t.RoomId == room) == 1 &&
                game.OperationFor(room)!.CostsMinor == before.CostsMinor+Rules.RepairCostMinor+Rules.Management.CleaningCostMinor,
                "Materials were not billed once for this combined job.");
        });

        test("Manage edits: a shop can stop trading, resume and preserve the new offer on reload", () =>
        {
            var game = NewGame(2);
            Build(game,"lobby",0,0);
            var id = Build(game,"shop",6,0);
            Check(game.RoomEdits(id).Contains(RoomEdit.Staff) && game.RoomEdits(id).Contains(RoomEdit.Price) &&
                !game.RoomEdits(id).Contains(RoomEdit.EndLease), "Shop controls do not match its operating model.");
            var alt = Rules.ProductsFor("Shop").First(p => p.Id != game.ProductForRoom(id)!.Id);
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Offering),productId:alt.Id));
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Open)));
            game = Restore(game);
            Check(!game.OperationFor(id)!.Open && game.ProductForRoom(id)?.Id == alt.Id &&
                game.OperationFor(id)!.PriceMinor == game.ProductSuggestedPrice(id), "Closure or offering did not persist.");
            Succeed(game.ApplyRoomEdit(Draft(game,id,RoomEdit.Open)));
            Check(game.OperationFor(id)!.Open,"Shop did not reopen.");
        });

        test("Manage edits: paid work rechecks cash and overlapping requests cannot duplicate charges", () =>
        {
            var (game,id) = TenantTower("studio");
            var quote = Draft(game,id,RoomEdit.Insulation);
            Succeed(game.World.ApplyOperatingTransaction(GameSession.InsulationCostMinor - 1 - game.World.CashMinor,
                game.Tick,"Fixture.Cash",null,"Change funding after opening the insulation form."));
            var bytes = game.Serialize();
            Check(!game.ApplyRoomEdit(quote).Success && game.Serialize() == bytes,"Unfunded upgrade ran.");
            game = NewGame(4);
            Build(game,"lobby",0,0);
            var hall = Build(game,"event-hall",6,0);
            var film = Build(game,"cinema",16,0);
            var first = Draft(game,hall,RoomEdit.Event);
            var second = Draft(game,hall,RoomEdit.Event);
            Succeed(game.ApplyRoomEdit(first));
            Check(!game.ApplyRoomEdit(second).Success && !game.RoomEdits(hall).Contains(RoomEdit.Event),
                "Prepared event could be submitted twice.");
            Succeed(game.ApplyRoomEdit(Draft(game,film,RoomEdit.Film),2));
            game = Restore(game);
            Check(game.OperationFor(film)!.Film == 2 && game.OperationFor(hall)!.EventPrepared &&
                game.World.Ledger.Count(e => e.Category == "Event.Preparation") == 1,
                "Screening or preparation failed to survive reload.");
        });
    }
}
