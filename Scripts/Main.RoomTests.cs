using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyRoomPresentations()
    {
        static void Check(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("Room presentation: " + error);
        }

        bool capture = OS.GetCmdlineUserArgs().Contains("--room-captures") && DisplayServer.GetName() != "headless";
        async Task Draw(string? name = null)
        {
            Refresh();
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!capture || name == null) return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/rooms-{name}.png") == Error.Ok, "Capture failed " + name);
        }

        _runner.SetSpeed(0);
        foreach (var d in Catalog.Definitions)
        {
            var art = Canvas.HandDrawnRoom(d);
            Check(art.GetWidth() == d.Width * 27 - 3 && art.GetHeight() == d.Height * 64 - 8, d.Id);
            Check(art == Canvas.HandDrawnRoom(d), "Unshared " + d.Id);
            var profile = RoomVisualProfile.For(d.Id);
            if (IsHousing(d)) Check(profile.Activity == RoomActivityPolicy.Household && profile.Vacancy ==
                (d.Operations.Model == "Home" ? RoomVacancyPolicy.Lease : RoomVacancyPolicy.Ownership),
                "Housing visual policy " + d.Id);
        }
        Session.Advance(620);
        await Draw("tokyo");
        Canvas.VerifyOccupantAnchors();
        var office = Session.RoomPresentations.Values.First(v => v.Room.DefinitionId == "office" && v.Inside > 0);
        ClickAt(office.Room.X, office.Room.Floor);
        Canvas.ChangeZoom(1.7f / Canvas.Zoom);
        FramePlacement(office.Room.X + 2, office.Room.Floor);
        await Draw("morning");
        var before = Session.Serialize();
        var oldPrefs = _preferences;
        _preferences = DistrictSettings.Load(null);
        Check(_preferences.TryCommit(oldPrefs.Current with { ReducedMotion = true }, out var error), error);
        await Draw("still");
        Canvas.Pan(new(-3900, 0));
        await Draw();
        Canvas.ResetView();
        await Draw();
        _preferences = oldPrefs;
        Check(Session.Serialize() == before, "Camera, motion or inspection mutated the session.");
        var copy = GameSession.Deserialize(Catalog, _rules, _locations, before);
        Check(copy.PresentationFor(office.Room.Id).Inside == office.Inside, "Reload changed presence.");
        Check(Session.SetOpen(office.Room.Id, false).Success, "Office closure failed.");
        var closed = Session.PresentationFor(office.Room.Id);
        Check(closed.State == RoomVisualState.Closed && closed.Inside == office.Inside,
            "Closure must retain everybody until departure.");
        await Draw("closed");
        Canvas.VerifyOccupantAnchors();
        VerifyTallLobbyOccupants();

        StartDistrict(new(DistrictScenario.Inhabited));
        _runner.SetSpeed(0);
        Canvas.ChangeZoom(1.8f / Canvas.Zoom);
        FramePlacement(15, 1);
        await Draw("vacant");
        if (capture && OS.GetCmdlineUserArgs().Contains("--room-motion")) await CaptureOpeningShift();
        Session.Advance(315);
        await Draw("arrival");
        Canvas.VerifyOccupantAnchors();
        Session.Advance(14340);
        for (int i = 0; i < 2700 && !Session.FoodOrders.Any(o => o.Status == FoodOrderStatus.Serving); i++)
            Session.Step();
        await Draw("lunch");
        Canvas.VerifyOccupantAnchors();
        Check(Session.RoomPresentations.Values.Any(v => v.Profile.Activity == RoomActivityPolicy.Counter && v.Workload > 0),
            "No active counter in lunch fixture.");
        var snapshot = Session.Serialize();
        var control = GameSession.Deserialize(Catalog, _rules, _locations, snapshot);
        foreach (int speed in new[] { 1, 2, 4 })
        {
            var clock = new FixedStepRunner(_rules);
            clock.SetSpeed(speed);
            int steps = clock.Advance(.1, Session.Step);
            control.Advance(steps);
            Canvas.VerifyOccupantAnchors();
            await Draw();
            Check(steps == 6 * speed && control.Serialize() == Session.Serialize(), "Speed or RNG changed.");
        }

        if (capture)
        {
            // Follow an actual booking through checkout without editing the saved fixture.
            var daytime = Session;
            Session = GameSession.Deserialize(Catalog, _rules, _locations, daytime.Serialize());
            try
            {
                Session.Advance(23 * 3600 - Session.ClockOriginSeconds - (int)Session.Tick);
                var home = World.Rooms.Single(r => r.DefinitionId == "condo");
                SelectedId = home.Id;
                await Draw("night");
                Canvas.VerifyOccupantAnchors();
                var hotel = World.Rooms.First(r => r.DefinitionId == "hotel-room");
                var stay = Session.HotelBookingFor(hotel.Id)!;
                Check(stay.Status == HotelBookingStatus.CheckedIn, "Guest went missing at night.");
                SelectedId = hotel.Id;
                Session.Advance((int)(stay.CheckoutAt - Session.Tick));
                Check(Session.OperationFor(hotel.Id)!.Dirty, "Checkout bypassed cleaning.");
                await Draw("checkout");
                for (int i = 0; i < 1800 && Session.ServiceTaskForRoom(hotel.Id)?.Status != ServiceTaskStatus.InProgress; i++)
                    Session.Step();
                Check(Session.PresentationFor(hotel.Id) is { State: RoomVisualState.Cleaning, StaffInside: 1 },
                    "Cleaner was not on site.");
                await Draw("housekeeping");
                Canvas.VerifyOccupantAnchors();
            }
            finally { Session = daytime; }
        }

        // Exercise the height cap and the last buildable bay on the same inhabited site.
        for (int f = 4; f <= ConstructionWorld.MaxFloor; f++)
        {
            Check(Session.BuildFloorSpan(f, 8, 14).Success, "Upper slab " + f);
            Check(Session.BuildRoom(f % 30 == 4 ? "utility-room" : "studio", 8, f).Success, "Room " + f);
            Check(Session.Transport.BuildStair(f - 1, 13, _rules.StairCostMinor).Success, "Stair " + f);
        }
        Check(Session.BuildRoom("shop", World.SiteWidth - 4, 0).Success, "East boundary.");
        var tall = Session.Serialize();
        Canvas.ResetView();
        FramePlacement(10, ConstructionWorld.MaxFloor - 3);
        await Draw("summit");
        FramePlacement(World.SiteWidth - 2, 0);
        await Draw();
        Check(Session.Serialize() == tall && Session.RoomPresentations.Count == World.Rooms.Count,
            "Culling changed the tower.");
        if (capture) await CaptureRoomGallery();
        GD.Print($"ROOMS_SMOKE_PASS: {Catalog.Definitions.Count} definitions, {World.Rooms.Count} rooms, " +
            $"{World.SiteWidth} bays, {World.Floors.Count} floors. Presence, queues, layout, pause, clock and save isolation.");
    }
}
