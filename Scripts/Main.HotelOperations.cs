using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    private void OpenHotelReport()
    {
        _scope = new();
        _investigating = null;
        _returnScope = null;
        _analyticsFinanceRoom = null;
        _analyticsTab = "Hotel";
        OpenAnalytics();
    }

    private void HotelDetails()
    {
        var heading = Row(6);
        heading.AddChild(Glyph("bed",24,Blue));
        heading.AddChild(Heading("Hotel nights",26));
        heading.AddChild(Space());
        heading.AddChild(AnalyticsAction("hotel-calendar","Reservations",() => OpenStayCalendar()));
        heading.AddChild(AnalyticsAction("hotel-rates","Rates",() => OpenPricing(null,"Hotel")));
        _analyticsBody.AddChild(heading);
        var period = AnalyticsPicker("period",PeriodLabels,Array.IndexOf(PeriodDays,_scope.Days),
            i => FilterAnalytics(_scope with { Days = PeriodDays[i] }), "Completed nights or the current night in progress");
        _analyticsBody.AddChild(period);
        var row = Session.HotelPerformance(_scope.Days);
        Note(_scope.Days == 0 ? $"Day {row.Day} so far  ·  Whole tower" :
            row.Day >= Session.Day ? "No completed nights in this period." :
            $"Day {row.Day} through Day {Session.Day-1}  ·  Whole tower");
        static string Amount(decimal? minor) => minor.HasValue
            ? "$"+(minor.Value/100m).ToString("N2",CultureInfo.InvariantCulture) : "N/A";
        Stats(("Occupancy",row.Occupancy.HasValue ? $"{row.Occupancy:N1}%" : "N/A"),
              ("Room revenue",FinanceMoney(row.EarnedMinor)),
              ("Average nightly rate",Amount(row.AverageRateMinor)),
              ("Revenue per available room",Amount(row.RevParMinor)));
        Breakdown("Sold room-nights",row.Sold.ToString("N0"),Green);
        Breakdown("Available room-nights",row.Rooms.ToString("N0"));
        Breakdown("Guest-nights",row.Guests.ToString("N0"));
        Breakdown("Average arrival wait",row.AverageWaitMinutes.HasValue ? $"{row.AverageWaitMinutes:N1} min" : "N/A");
        Breakdown("Late room releases",row.LateReleases.ToString("N0"),Gold);
        Breakdown("Ancillary income",FinanceMoney(row.AncillaryMinor),Green);
        Note("Revenue is allocated by night. Local rooms charge at midnight. Other hotels charge at check-in.");
        var title = Row();
        title.AddChild(Heading("Hotel services",23));
        title.AddChild(Space());
        title.AddChild(Text("Live  ·  Today",14,Accent));
        _analyticsBody.AddChild(title);
        var sites = World.Rooms.Where(r => HotelCatalog.Find(r.DefinitionId)?.IsService == true).ToArray();
        if (sites.Length == 0) Note("Add reception, housekeeping or guest facilities under Build → Hotel.");
        foreach (var site in sites)
        {
            var stack = Column(2);
            var head = Row(6);
            head.AddChild(Text(Catalog.Get(site.DefinitionId).Name,16,Ink));
            head.AddChild(Space());
            head.AddChild(Text($"#{site.Id}  ·  {FloorName(site.Floor)}",14,Accent));
            stack.AddChild(head);
            stack.AddChild(Wrap(HotelFacilitySummary(site),15,Muted));
            _analyticsBody.AddChild(Surface(stack,"10263f",10,7));
        }
    }

    private string HotelFacilitySummary(RoomInstance room)
    {
        var op = Session.OperationFor(room.Id)!;
        if (!op.Open) return "Closed";
        if (!Session.HasUtilities(room.Id)) return "No utilities";
        if (op.Staff == 0) return "No staff on duty";
        if (room.DefinitionId == "hotel-luggage")
            return $"{Session.HotelBookings.Count(b => b.LuggageRoomId == room.Id)} / 24 parties with stored bags";
        if (room.DefinitionId == "hotel-reception")
        {
            var parties = Session.HotelBookings.Where(b => b.DeskRoomId == room.Id).ToArray();
            int waiting = parties.Count(b => b.DeskStatus == "Desk busy");
            return $"{parties.Count(b => b.Plan?.DeskDueAt > 0)} / {Math.Min(2,op.Staff)} desks in use  ·  {waiting} waiting" +
                (waiting > 0 ? "  ·  Desk busy" : "");
        }
        return Session.HotelServiceLine(room.Id);
    }

    private void ManageHotelService(VBoxContainer body,RoomInstance room,RoomOperation op)
    {
        var design = HotelCatalog.Find(room.DefinitionId)!;
        body.AddChild(Heading("Service coverage",23));
        RoomFact(body,"Staff on duty",$"{op.Staff} / {design.Staff}");
        RoomNote(body,design.Coverage);
        RoomNote(body,HotelFacilitySummary(room));
        if (Session.StaffSummaries.FirstOrDefault(d => d.DepotRoomId == room.Id) is { } workers)
        {
            RoomFact(body,"Available",workers.Available.ToString());
            RoomFact(body,"Traveling",workers.Traveling.ToString());
            RoomFact(body,"Work in progress",workers.Working.ToString());
            RoomFact(body,"Returning or blocked",workers.ReturningOrBlocked.ToString());
            foreach (var job in Session.ServiceTasks.Where(t => t.DepotRoomId == room.Id && t.FinishedTick == null).Take(6))
                RoomNote(body,$"#{job.Id}   {job.Kind}   ·   Unit #{job.RoomId}\n{job.Status}   {job.Reason}");
        }
        foreach (var entry in Session.HotelBenefitOrders.Where(o => o.FacilityId == room.Id && o.Day == Session.Day).TakeLast(6))
            RoomNote(body,$"Order #{entry.Id}   ·   Guest #{entry.PersonId}   ·   {entry.Status}   {entry.Reason}");
        HotelActions(body,null);
    }

    private void HotelActions(VBoxContainer body,long? id)
    {
        var buttons = Row(6);
        buttons.AddChild(ManageButton("hotel-reserve","Reservations",() => OpenStayCalendar(id)));
        buttons.AddChild(ManageButton("hotel-report","Hotel report",OpenHotelReport));
        body.AddChild(buttons);
    }

    private void HotelGuestActions(VBoxContainer body, HotelBooking stay)
    {
        RoomNote(body,$"{StayDates(stay)}   ·   Room #{stay.RoomId}   ·   {stay.PartySize} {(stay.PartySize == 1 ? "guest" : "guests")}\n{StayExtras(stay)}");
        RoomNote(body,LocalRoomCatalog.Find(World.Rooms.First(r => r.Id == stay.RoomId).DefinitionId) != null
            ? "Each occupied night is charged at midnight."
            : stay.CheckedInAt > 0 ? "Paid at check-in" : "Payment due at check-in");
        if (stay.LuggageRoomId is long bag) RoomNote(body,$"Bags stored in #{bag}");
        if (stay.Status != HotelBookingStatus.CheckedIn) return;
        var guest = new OptionButton { Name = "StayGuest" };
        foreach (long person in stay.Members) guest.AddItem($"Guest #{person}");
        guest.Select(0);
        body.AddChild(guest);
        var actions = new GridContainer { Columns = 2 };
        foreach (var (id,label) in new[] { ("hotel-breakfast","Breakfast"),("hotel-pantry","Tray  $20"),
            ("hotel-concierge","Concierge"),("hotel-lounge","Club lounge") })
        {
            if (id == "hotel-breakfast" && !stay.Breakfast || id == "hotel-lounge" && !stay.Club) continue;
            var button = ManageButton("order-"+id,label,() =>
            {
                var result = EditSession().RequestHotelBenefit(stay.PersonId+guest.Selected,id);
                ApplyOperation(result);
                RefreshManage();
            });
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            actions.AddChild(button);
        }
        body.AddChild(actions);
        foreach (var order in Session.HotelBenefitOrders.Where(o => o.BookingId == stay.Id).TakeLast(5))
            RoomNote(body,$"{Catalog.Get(order.Design).Name}  ·  Guest #{order.PersonId}\n{order.Status}  {order.Reason}");
    }
}
