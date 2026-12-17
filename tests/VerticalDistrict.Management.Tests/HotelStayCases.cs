using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterHotelStayCases(Action<string,Action> test)
    {
        test("Hotel stays: calendar, shared beds, overlapping nights and atomic moves", HotelCalendar);
        test("Hotel stays: reception, two passengers, turnover, bags and same-day changeover", HotelTurnover);
        test("Hotel stays: family, private stair, restaurant and one charge per stay", HotelFamily);
        test("Hotel stays: a step-free booking cannot use stairs", HotelAccess);
    }

    private static void HotelCalendar()
    {
        var g = PricingTower();
        long d = Build(g,HotelRoomTypes.Double,8,0), t = Build(g,HotelRoomTypes.Twin,13,0);
        long other = Build(g,HotelRoomTypes.Twin,18,0);
        Check(!g.ReserveHotel(d,8,3,2,true).Success && !g.ReserveHotel(t,8,3,3).Success, "Invalid bed or capacity match.");
        var stay = g.ReserveHotel(t,8,3,2,true);
        Succeed(stay);
        string before = g.Serialize();
        Check(!g.ReserveHotel(t,10,2).Success && !g.MoveHotelBooking(stay.EntityId!.Value,d).Success && before == g.Serialize(),
            "Invalid reservation or move changed inventory.");
        Succeed(g.ReserveHotel(t,11,1));
        Succeed(g.SetPrice(other,1));
        Succeed(g.MoveHotelBooking(stay.EntityId!.Value,other));
        g = Restore(g);
        var moved = g.HotelBookings.Single(b => b.Id == stay.EntityId);
        Check(moved.RoomId == other && moved.ArrivalDay == 8 && moved.DepartureDay == 11 && moved.AgreedNightlyPriceMinor == 20_000 &&
            moved.Status == HotelBookingStatus.Scheduled && g.HotelBookingFor(other) == null, "Reassignment changed the quote, dates or physical readiness.");
        Succeed(g.CancelHotelBooking(moved.Id));
        Check(!g.CancelHotelBooking(moved.Id).Success && Restore(g).Serialize() == g.Serialize(), "Cancelled twice or changed calendar on load.");
    }

    private static void HotelTurnover()
    {
        var g = PricingTower();
        long desk = Build(g,"hotel-reception",5,0);
        long room = Build(g,HotelRoomTypes.Double,10,0);
        Build(g,"hotel-housekeeping",15,0);
        long bags = Build(g,"hotel-luggage",20,0);
        var a = g.ReserveHotel(room,1,1,2);
        var b = g.ReserveHotel(room,2,1,2);
        Succeed(a); Succeed(b);
        Until(g,() => g.HotelBookingFor(room)?.Plan?.DeskDueAt > 0,15*3600,"No party reached reception.");
        var line = g.HotelBookingFor(room)!;
        Check(line.DeskRoomId == desk && line.Plan!.DeskDueAt - line.DeskArrivedAt == 300 &&
            line.Members.All(id => g.Transport.JourneyFor(id)!.State == VerticalDistrict.Core.Transport.JourneyState.Arrived),
            "Reception processed a party before arrival or without an active clerk.");
        g = Restore(g);
        Until(g,() => g.HotelBookingFor(room)?.Status == HotelBookingStatus.CheckedIn,1200,"Desk did not release its guests.");
        long end = g.HotelBookingFor(room)!.CheckoutAt;
        Check(g.Occupancy(room) == 2, "Party members did not enter the room together.");
        Succeed(g.SetPrice(room,1));
        g.Advance(checked((int)(end - g.Tick)));
        Check(g.OperationFor(room)!.Dirty && g.HotelBookings.Single(v => v.Id == b.EntityId) is
            { Status: HotelBookingStatus.Scheduled, LuggageRoomId: long luggage } && luggage == bags, "Lost luggage or future reservation at checkout.");
        g = Restore(g);
        Until(g,() => g.HotelBookingFor(room)?.Status == HotelBookingStatus.CheckedIn,5*3600,"No second check-in after cleaning.");
        Check(g.HotelBookingFor(room) is { AgreedNightlyPriceMinor: 20_000 } next && next.Id == b.EntityId &&
            g.ServiceTasks.Count(task => task.RoomId == room && task.Status == ServiceTaskStatus.Completed) == 1 &&
            g.World.Ledger.Count(e => e.EntityId == room && e.Category == "Sales.Hotel" && e.AmountMinor == 20_000) == 2,
            "Turnover changed the next rate, duplicated a job or charged per guest.");
    }

    private static void HotelFamily()
    {
        var g = PricingTower();
        Succeed(g.BuildFloorSpan(1,0,45));
        long suite = Build(g,"hotel-duplex-suite",8,0);
        Build(g,"service-room",16,0);
        long dining = Build(g,"cafe",24,0);
        Succeed(g.ReserveHotel(suite,1,3,4));
        Until(g,() => g.HotelBookingFor(suite)?.Status == HotelBookingStatus.CheckedIn,14*3600,"Family absent.");
        var stay = g.HotelBookingFor(suite)!;
        Check(stay.PartySize == 4 && stay.Members.All(p => g.CanUsePrivateStair(suite,p)) && !g.CanUsePrivateStair(suite,999_999) &&
            g.World.Ledger.Single(e => e.Category == "Sales.Hotel").AmountMinor == 3 * stay.AgreedNightlyPriceMinor,
            "Private stairs, party or unit price.");
        Until(g,() => stay.Members.Any(id => g.OutingFor(id)?.DestinationRoomId == dining),24*3600,"No restaurant outing.");
        g = Restore(g);
        Check(g.HotelBookingFor(suite)?.Id == stay.Id && g.HotelStateFor(suite) == HotelReadiness.Occupied,
            "An absent guest lost the assigned room.");
    }

    private static void HotelAccess()
    {
        var g = PricingTower();
        Succeed(g.BuildFloorSpan(1,0,40));
        Succeed(g.Transport.BuildStair(0,5,Rules.StairCostMinor));
        long adapted = Build(g,"hotel-step-free-double",10,1);
        Check(g.IsAccessible(adapted) && !g.ReserveHotel(adapted,2,1,1,stepFree:true).Success &&
            g.HotelWaitReason(adapted) == "No step-free route","Stairs marketed as accessible.");
        Succeed(g.Transport.InstallBank(new BankDefinition(1,27,0,1,[0,1],12),Rules.ElevatorCostMinor));
        var hold = g.ReserveHotel(adapted,1,1,2,stepFree:true);
        Succeed(hold);
        long fallback = Build(g,"hotel-step-free-double",18,0);
        Succeed(g.SetPrice(fallback,long.MaxValue));
        Succeed(g.Transport.SetBankOutOfService(1,true));
        Check(g.HotelWaitReason(adapted) == "No step-free route" && g.HotelStateFor(adapted) == HotelReadiness.Unavailable,
            "Lost lift was still advertised.");
        g = Restore(g);
        Until(g,() => g.HotelBookingFor(fallback)?.Status == HotelBookingStatus.CheckedIn,15*3600,"No accessible alternative.");
        var moved = g.HotelBookingFor(fallback)!;
        Check(moved.Id == hold.EntityId && moved.StepFree && moved.AgreedNightlyPriceMinor == 20_000 &&
            moved.Plan!.OriginalRoomId == adapted && g.HotelBookingFor(adapted) == null &&
            g.World.Ledger.Single(e => e.Category == "Sales.Hotel").AmountMinor == 20_000 && g.Serialize() == Restore(g).Serialize(),
            "Losing a lift duplicated, repriced or dropped an accessible stay.");
    }
}
