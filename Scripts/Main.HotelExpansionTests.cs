using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyHotelExpansion()
    {
        static void Check(bool success,string detail)
        {
            if (!success) throw new InvalidOperationException("Hotel expansion: "+detail);
        }
        async Task Layout()
        {
            for (int i=0;i<4;i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string key)
        {
            await Layout();
            if (DisplayServer.GetName() == "headless" || !OS.GetCmdlineUserArgs().Contains("--hotel-captures")) return;
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/hotel-{key}.png") == Error.Ok,"Capture "+key);
        }
        void Must(CommandResult result) => Check(result.Success,result.Message);
        foreach (var city in _locations.Locations)
        {
            var tower = new GameSession(Catalog,_rules,_locations,city.Id,city.Sites.First().Id,true);
            Must(tower.BuildLobby(0,0,4,1));
            Must(tower.BuildFloorSpan(1,0,165));
            Must(tower.Transport.BuildStair(0,5,_rules.StairCostMinor));
            int x = 7;
            foreach (var design in HotelCatalog.All)
            {
                Must(tower.BuildRoom(design.Id,x,0));
                if (design.Id == HotelCatalog.Sky)
                {
                    Check(!tower.Transport.ValidateStair(0,x+1).Success && !tower.Transport.CanReach(1,x+1,0,1),
                        "Upper void landing or walkway.");
                }
                x += design.Width;
            }
            Check(tower.RoomOffers("Hotel").Count == 24,"Hotel inventory includes a service or duplicates an upper floor.");
        }
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        ResetSessionView();
        _runner.SetSpeed(0);
        Must(Session.BuildLobby(0,0,4,1));
        Must(Session.BuildFloorSpan(1,0,44));
        Must(Session.Transport.BuildStair(0,6,_rules.StairCostMinor));
        long Build(string name,int x,int floor = 0)
        {
            var result = Session.BuildRoom("hotel-"+name,x,floor);
            Must(result); return result.EntityId!.Value;
        }
        Build("housekeeping",4);
        Build("reception",7);
        Build("luggage",10);
        Build("laundry",12);
        Build("breakfast",14);
        Build("pantry",19);
        Build("lounge",21);
        long first = Build("standard-double",26), twin = Build("standard-twin",29);
        long family = Build("family-room",32);
        long suite = Build("duplex-suite",36);
        long junior = Build("junior-suite",9,1);
        long king = Build("deluxe-king",14,1);
        Build("executive-suite",20,1);
        Check(RoomAt(37,1)?.Id == suite,"Upper floor did not resolve to the suite.");
        var initial = Session.Serialize();
        Check(!Session.BuildRoom(HotelCatalog.Sky,9,0).Success && !Session.BuildRoom(HotelCatalog.Sky,0,249).Success &&
            initial == Session.Serialize(),"Blocked suite partially placed or charged.");
        Must(Session.ReserveHotel(family,7,1));
        Must(Session.ReserveHotel(first,1,2,2));
        Must(Session.ReserveHotel(first,3,2,1));
        Must(Session.ReserveHotel(twin,1,1,2,true));
        Must(Session.ReserveHotel(suite,3,3,3,true));
        Must(Session.ReserveHotel(junior,4,2));
        Must(Session.ReserveHotel(king,2,3,2));
        Refresh();
        FramePlacement(25,0);
        ShowBuildCategory("Hotel");
        await Layout();
        foreach (var (group,count) in new[] { ("guest rooms",17),("suites",8),("hotel services",8),("all",33) })
        {
            _hotelTabs[group].EmitSignal(BaseButton.SignalName.Pressed);
            await Layout();
            int local = group is "guest rooms" or "all" ? ThemedRooms.Count(r => r.Role == "Hotel") : 0;
            Check(_roomList.GetChildCount() == count + local,"Group "+group);
            if (group == "suites") await Capture("suites");
            if (group == "hotel services") await Capture("facilities");
        }
        long listed = Session.OperationFor(family)!.PriceMinor;
        Must(Session.SetPrice(family,long.MaxValue));
        Session.Advance(8*3600);
        Must(Session.SetPrice(family,listed));
        Check(Session.HotelBookingFor(twin)?.Status == HotelBookingStatus.CheckedIn,"Twin check-in.");
        ShowSidebarHome(true);
        Refresh();
        ManageWorldRoom(family);
        await Layout();
        void Click(string key) => _manageControls[key].EmitSignal(BaseButton.SignalName.Pressed);
        Click("detail-tab-Booking");
        await Layout();
        Click("hotel-reserve");
        await Layout();
        T ControlOf<T>(string key) where T:Control => (T)_stayWindow!.FindChild(key,true,false)!;
        void Press(string key) => ControlOf<Button>(key).EmitSignal(BaseButton.SignalName.Pressed);
        Check(_stayWindow?.Visible == true,"Calendar not open.");
        Press($"Cell{family}D2");
        ControlOf<SpinBox>("Party").Value = 4;
        ControlOf<SpinBox>("Nights").Value = 3;
        ControlOf<CheckBox>("Breakfast").ButtonPressed = true;
        Press("Reserve");
        await Layout();
        var stay = Session.HotelBookings.Single(b => b.RoomId == family && b.ArrivalDay == 2);
        Check(stay.PartySize == 4 && stay.Nights == 3 && stay.Breakfast && ControlOf<Button>("Reserve").Disabled,
            "Room, dates or overlapping reservation.");
        await Capture("calendar");
        Press("Close");
        await Layout();
        Click("hotel-report");
        await Capture("performance");
        Check(AnalyticsOpen && _analyticsTab == "Hotel" && Session.HotelPerformance().Guests >= 4,"Hotel night totals.");
        CloseAnalytics();
        await Layout();
        var saved = Session.Serialize();
        Session = GameSession.Deserialize(Catalog,_rules,_locations,saved);
        Check(Session.Serialize() == saved,"Reloading the checked-in and future parties changed state.");
        ResetSessionView();
        _runner.SetSpeed(0);
        OpenStayCalendar(family);
        await Layout();
        Press("Cancel"+stay.Id);
        Check(Session.HotelBookings.Single(b => b.Id == stay.Id).Status == HotelBookingStatus.Cancelled,"Cancellation.");
        Press("Close");
        await Layout();
        GD.Print("HOTEL_EXPANSION_PASS: 32 designs in all 13 cities, four build filters, blocked suites, private void, booking calendar, simultaneous guests, reports and saved holds.");
    }
}
