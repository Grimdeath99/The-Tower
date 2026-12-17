using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterHotelReportCases(Action<string,Action> test)
    {
        test("Hotel report: empty and offline inventory distinguish undefined ratios from zero", HotelReportUndefined);
        test("Hotel report: three prepaid family nights and twelve guest-nights archive exactly", HotelReportFamily);
        test("Hotel report: a pantry delivery, an unavailable room and a late turnover stay independent", HotelReportExtras);
    }

    private static void AdvanceHotelReport(GameSession game, long day, int hour = 0)
    {
        long target = (day - 1) * 86400 + hour * 3600 - game.ClockOriginSeconds;
        game.Advance(checked((int)(target - game.Tick)));
    }

    private static void HotelReportUndefined()
    {
        var g = PricingTower();
        Check(g.HotelPerformance() is { Rooms:0, Sold:0, Guests:0, Occupancy:null, AverageRateMinor:null,
            RevParMinor:null, AverageWaitMinutes:null }, "Empty tower needs N/A.");
        Build(g,"hotel-reception",5,0);
        Succeed(g.BuildFloorSpan(1,0,45));
        long suite = Build(g,"hotel-duplex-suite",10,0);
        Check(g.HotelPerformance() is { Rooms:1, Sold:0, Guests:0, Occupancy:0, AverageRateMinor:null,
            RevParMinor:0, AverageWaitMinutes:null }, "Double-counted an upper floor, a service or an unsold night.");
        Succeed(g.ReserveHotel(suite,7,2,4));
        Check(g.HotelPerformance().Sold == 0, "A future hold counted as an earned night.");
        Succeed(g.SetOpen(suite,false));
        Check(g.HotelPerformance() is { Rooms:0, Occupancy:null, RevParMinor:null }, "Closed unit stayed in supply.");
        AdvanceHotelReport(g,2);
        var loaded = Restore(g);
        Check(loaded.HotelPerformance(1) == g.HotelPerformance(1) && loaded.HotelPerformance(1).Rooms == 0,
            "Closed room entered archived availability.");
    }

    private static void HotelReportFamily()
    {
        var g = PricingTower();
        Build(g,"hotel-housekeeping",4,0);
        long family = Build(g,"hotel-family-room",8,0);
        long spare = Build(g,HotelRoomTypes.Twin,13,0);
        Succeed(g.SetPrice(spare,long.MaxValue));
        Succeed(g.ReserveHotel(family,1,3,4));
        Succeed(g.SetPrice(family,long.MaxValue));
        Until(g,() => g.HotelBookingFor(family)?.Status == HotelBookingStatus.CheckedIn,12*3600,"Family missing.");
        var stay = g.HotelBookingFor(family)!;
        Check(stay.AgreedNightlyPriceMinor == 29_000 &&
            g.World.Ledger.Single(e => e.Category == "Sales.Hotel").AmountMinor == 87_000,
            "The 145% index must cover the entire party for one night, prepaid once for three nights.");
        var projected = g.HotelPerformance();
        Check(projected is { Day:1, Rooms:2, Sold:1, Guests:4, EarnedMinor:29_000, AncillaryMinor:0,
            Arrivals:1, Occupancy:50m, AverageRateMinor:29_000m, RevParMinor:14_500m } &&
            projected.WaitSeconds == stay.Plan!.WaitSeconds && projected.AverageWaitMinutes == stay.Plan.WaitSeconds / 60m,
            $"Room cash and earned revenue were confused. {projected}");
        var control = Restore(g);
        for (int day = 2; day <= 4; day++)
        {
            AdvanceHotelReport(g,day);
            var night = g.HotelPerformance(1);
            Check(night.Day == day - 1 && night.Sold == 1 && night.Guests == 4 && night.EarnedMinor == 29_000 &&
                night.Arrivals == (day == 2 ? 1 : 0) && (day == 2 || night.AverageWaitMinutes == null),
                $"One night was lost, overextended or paid twice. {night}");
            g = Restore(g);
        }
        AdvanceHotelReport(control,4);
        var period = g.HotelPerformance(3);
        Check(period is { Day:1, Sold:3, Guests:12, EarnedMinor:87_000, AncillaryMinor:0, Arrivals:1, AverageRateMinor:29_000m }
            && period.WaitSeconds == stay.Plan!.WaitSeconds && period.RevParMinor == 87_000m / period.Rooms &&
            period.Occupancy == 300m / period.Rooms && period == g.HotelPerformance(30) &&
            g.HotelPerformance().Sold == 0 && g.HotelPerformance(2).Sold == 2 && g.Serialize() == control.Serialize(),
            $"Period totals changed across a midnight or reload. {period}");
        Check(g.World.Ledger.Count(e => e.Category == "Sales.Hotel") == 1, "Archived nights collected new cash.");
        string saved = g.Serialize();
        for (int i = 0; i < 10; i++) _ = g.HotelPerformance(3);
        Check(saved == g.Serialize(),"Reading analytics altered the tower.");
        foreach (var (field,value) in new[] { ("day",9), ("sold",50), ("guests",12), ("earnedMinor",-1) })
        {
            var bad = JsonNode.Parse(saved)!;
            bad["hotelNights"]![1]![field] = value;
            bool rejected = false;
            try { GameSession.Deserialize(Catalog,Rules,Locations,bad.ToJsonString()); }
            catch (SaveValidationException) { rejected = true; }
            Check(rejected, "Invalid hotel history accepted for " + field);
        }
    }

    private static void HotelReportExtras()
    {
        var g = PricingTower();
        long room = Build(g,HotelRoomTypes.Double,6,0);
        long pantry = Build(g,"hotel-pantry",11,0);
        Succeed(g.ReserveHotel(room,1,1));
        Succeed(g.SetPrice(room,long.MaxValue));
        Until(g,() => g.HotelBookingFor(room)?.Status == HotelBookingStatus.CheckedIn,12*3600,"No guest for tray.");
        var guest = g.HotelBookingFor(room)!.PersonId;
        Succeed(g.RequestHotelBenefit(guest,"hotel-pantry"));
        Check(g.HotelPerformance().AncillaryMinor == 0, "Accepted tray already counted as revenue.");
        Until(g,() => g.HotelBenefitOrders.Single().Status == "Completed",1800,"No delivery.");
        AdvanceHotelReport(g,2);
        g = Restore(g);
        Check(g.HotelPerformance(1) is { EarnedMinor:20_000, AncillaryMinor:2_000, Sold:1, Guests:1 } &&
            g.World.Ledger.Single(e => e.EntityId == pantry && e.Category == "Sales.Food").AmountMinor == 2000,
            "Food and room charges merged.");
        AdvanceHotelReport(g,2,14);
        Check(g.HotelPerformance() is { Rooms:0, Sold:0, EarnedMinor:0, LateReleases:0 } &&
            g.OperationFor(room)!.Dirty, "Dirty unit counted before its release.");
        Build(g,"hotel-housekeeping",15,0);
        Until(g,() => g.HotelStateFor(room) == HotelReadiness.Available,2*3600,"No late release.");
        Check(g.HotelPerformance() is { Rooms:1, Sold:0, LateReleases:1 }, "Missed a late room release.");
        AdvanceHotelReport(g,3);
        var period = Restore(g).HotelPerformance(2);
        Check(period is { Rooms:2, Sold:1, Guests:1, LateReleases:1, EarnedMinor:20_000, AncillaryMinor:2_000,
            Occupancy:50m, RevParMinor:10_000m, AverageRateMinor:20_000m }, $"Unexpected two-day totals. {period}");
    }
}
