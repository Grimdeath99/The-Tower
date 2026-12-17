using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterHotelServiceCases(Action<string,Action> test)
    {
        test("Hotel services: simultaneous checkout, three cleaners, interrupted work and separate linen runs", HotelTurnoverCases);
        test("Hotel services: breakfast redeemed once, saved seats and paid pantry delivery", HotelBreakfastAndTray);
        test("Hotel services: cancelled room delivery, club eligibility and concierge", HotelFacilityAccess);
    }

    private static GameSession HotelServiceFixture()
    {
        var g = new GameSession(Catalog,Rules,Locations,sandbox:true);
        Succeed(g.BuildLobby(0,0,4,1));
        Build(g,"hotel-housekeeping",4,0);
        Build(g,"hotel-reception",7,0);
        Build(g,"hotel-luggage",10,0);
        return g;
    }

    private static void HotelTurnoverCases()
    {
        var g = HotelServiceFixture();
        long laundry = Build(g,"hotel-laundry",12,0);
        long depot = g.World.Rooms.Single(r => r.DefinitionId == "hotel-housekeeping").Id;
        long[] rooms = Enumerable.Range(0,4).Select(i => Build(g,i == 3 ? HotelRoomTypes.Twin : HotelRoomTypes.Double,16+i*3,0)).ToArray();
        foreach (long id in rooms) Succeed(g.ReserveHotel(id,1,1,2,id == rooms[3]));
        Until(g,() => g.HotelBookings.Count(b => b.LuggageRoomId != null) == 4, 5*3600, "Early arrivals never checked bags.");
        g = Restore(g);
        Until(g,() => g.HotelBookings.Count(b => b.Status == HotelBookingStatus.CheckedIn) == 4,5*3600,"Four parties did not complete check-in.");
        Check(g.World.Ledger.Count(e => e.Category == "Sales.Hotel") == 4, "Incorrect payment count for guest parties.");
        long checkout = g.HotelBookings.Max(b => b.CheckoutAt);
        g.Advance(checked((int)(checkout-g.Tick)));
        Check(g.HotelBookings.All(b => b.Status == HotelBookingStatus.CheckedOut),"Simultaneous checkout.");
        Until(g,() => rooms.Count(id => g.RoomCareFor(id)?.Status == ServiceTaskStatus.InProgress) == 3,600,"Three cleaners never arrived.");
        var workers = g.ServiceTasks.Where(t => t.DepotRoomId == depot && t.Status == ServiceTaskStatus.InProgress).ToArray();
        Check(workers.Length == 3 && workers.All(t => t.WorkDueTick - t.UpdatedTick ==
            HotelCatalog.Find(g.World.Rooms.Single(r => r.Id == t.RoomId).DefinitionId)!.CleanMinutes * 60L),
            "Wrong turnout or active cleaning time.");
        var sample = workers[0];
        g.Advance(120);
        var left = sample.WorkDueTick - g.Tick;
        Succeed(g.SetOpen(depot,false));
        Check(g.RoomCareFor(sample.RoomId) is { Status: ServiceTaskStatus.Blocked } blocked && blocked.Id == sample.Id,
            "Interrupted job identity lost.");
        g = Restore(g);
        Succeed(g.SetOpen(depot,true));
        Until(g,() => g.RoomCareFor(sample.RoomId)?.Status == ServiceTaskStatus.InProgress,600,"No reassignment.");
        var resumed = g.RoomCareFor(sample.RoomId)!;
        Check(resumed.Id == sample.Id && resumed.WorkDueTick - resumed.UpdatedTick == left, "Interrupted work restarted.");
        var replay = Restore(g);
        g.Advance(7200); replay.Advance(7200);
        Check(g.Serialize() == replay.Serialize() && rooms.All(id => !g.OperationFor(id)!.Dirty && g.StockFor(id)?.DirtyLinen == 0) &&
            g.ServiceFor(laundry)!.Stock == 5 && rooms.All(id => g.World.Ledger.Count(e => e.Category == "Maintenance.Cleaning" &&
                e.EntityId == id && e.TimestampTicks >= checkout) == 1), "Cleaning, supplies or payment replay diverged.");
    }

    private static void HotelBreakfastAndTray()
    {
        var g = HotelServiceFixture();
        long room = Build(g,HotelRoomTypes.Double,12,0);
        long buffet = Build(g,"hotel-breakfast",16,0), pantry = Build(g,"hotel-pantry",22,0);
        Succeed(g.ReserveHotel(room,1,1,breakfast:true));
        Until(g,() => g.HotelBookingFor(room)?.Status == HotelBookingStatus.CheckedIn,8*3600,"No breakfast guest.");
        long guest = g.HotelBookingFor(room)!.PersonId;
        Succeed(g.RequestHotelBenefit(guest,"hotel-pantry"));
        Check(!g.RequestHotelBenefit(guest,"hotel-pantry").Success,"Duplicate order accepted.");
        Until(g,() => g.HotelBenefitOrders.Single().Status == "Delivering",900,"No runner.");
        var replay = Restore(g);
        g.Advance(600); replay.Advance(600);
        Check(g.Serialize() == replay.Serialize() && g.HotelBenefitOrders.Single().Status == "Completed" &&
            g.World.Ledger.Single(e => e.EntityId == pantry && e.Category == "Sales.Food").AmountMinor == GameSession.HotelTrayPriceMinor,
            "Missing or duplicate tray payment.");
        Check(g.DiningNeedMet(guest,"Meal"),"Room service ignored the dining allowance.");
        var bad = System.Text.Json.Nodes.JsonNode.Parse(g.Serialize())!;
        bad["hotelServices"]!["orders"]![0]!["status"] = "Ready";
        bool rejected = false;
        try { GameSession.Deserialize(Catalog,Rules,Locations,bad.ToJsonString()); }
        catch (VerticalDistrict.Core.Persistence.SaveValidationException) { rejected = true; }
        Check(rejected,"Paid delivery returned to the kitchen queue after loading.");
        g = Restore(g);
        Until(g,() => g.HotelBenefitOrders.Any(o => o.FacilityId == buffet && o.Status == "Seated"),19*3600,"No served breakfast.");
        Check(g.HotelServiceOccupancy(buffet) == 1 && g.HotelBookingFor(room)?.PersonId == guest,"Seat or room assignment lost.");
        replay = Restore(g);
        g.Advance(2000); replay.Advance(2000);
        Check(g.Serialize() == replay.Serialize() && g.HotelServiceOccupancy(buffet) == 0 &&
            g.HotelBenefitOrders.Count(o => o.FacilityId == buffet && o.Status == "Completed") == 1 &&
            g.DiningNeedMet(guest,"Meal") && !g.RequestHotelBenefit(guest,"hotel-breakfast").Success &&
            g.World.Ledger.Count(e => e.Category == "Sales.Hotel") == 1 &&
            !g.World.Ledger.Any(e => e.EntityId == buffet && e.AmountMinor > 0),"Breakfast redeemed or charged twice.");
    }

    private static void HotelFacilityAccess()
    {
        var g = HotelServiceFixture();
        long room = Build(g,HotelRoomTypes.Double,12,0);
        long lounge = Build(g,"hotel-lounge",16,0), pantry = Build(g,"hotel-pantry",22,0);
        long other = Build(g,HotelRoomTypes.Twin,25,0);
        Build(g,"hotel-concierge",28,0);
        Build(g,"cafe",31,0);
        Succeed(g.ReserveHotel(room,1,1,club:true));
        Succeed(g.ReserveHotel(other,1,1));
        Until(g,() => g.HotelBookings.Count(b => b.Status == HotelBookingStatus.CheckedIn) == 2,8*3600,"No club guest.");
        long guest = g.HotelBookingFor(room)!.PersonId;
        long standard = g.HotelBookingFor(other)!.PersonId;
        Check(!g.RequestHotelBenefit(standard,"hotel-lounge").Success,"Club accessed without entitlement.");
        Succeed(g.RequestHotelBenefit(guest,"hotel-lounge"));
        Succeed(g.RequestHotelBenefit(standard,"hotel-pantry"));
        Until(g,() => g.HotelServiceOccupancy(lounge) == 1,180,"Lounge guest absent.");
        Succeed(g.SetOpen(pantry,false));
        g = Restore(g);
        g.Advance(1500);
        Check(!g.World.Ledger.Any(e => e.Category == "Sales.Food" && e.EntityId == pantry) &&
            g.HotelBenefitOrders.Any(o => o.FacilityId == pantry && o.Status == "Cancelled") && g.HotelServiceOccupancy(lounge) == 0,
            "Cancelled order charged or lounge failed to release.");
        Succeed(g.RequestHotelBenefit(standard,"hotel-concierge"));
        g = Restore(g);
        g.Advance(700);
        Check(g.HotelBenefitOrders.Any(o => o.PersonId == standard && o.Design == "hotel-concierge" && o.Status == "Completed" &&
            o.SuggestedRoomId != null),"No accessible food suggestion.");
    }
}
