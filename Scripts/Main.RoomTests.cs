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
        VerifyRoomSprites(Check);
        Session.Advance(620);
        await Draw("tokyo");
        Canvas.VerifyOccupantAnchors();
        var office = Session.RoomPresentations.Values.First(v => v.Room.DefinitionId == "office" && v.Inside > 0);
        await VerifyStandardOfficeSprites(office, Check);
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
                for (int i = 0; i < 1800 && Session.RoomCareFor(hotel.Id)?.Status != ServiceTaskStatus.InProgress; i++)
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
            Check(Session.Transport.BuildStair(f - 1, 14 - PlacementWidth("stair"), _rules.StairCostMinor).Success, "Stair " + f);
        }
        Check(Session.BuildRoom("shop", World.SiteWidth - Catalog.Get("shop").Width, 0).Success, "East boundary.");
        var tall = Session.Serialize();
        Canvas.ResetView();
        FramePlacement(10, ConstructionWorld.MaxFloor - 3);
        await Draw("summit");
        FramePlacement(World.SiteWidth - 2, 0);
        await Draw();
        Check(Session.Serialize() == tall && Session.RoomPresentations.Count == World.Rooms.Count,
            "Culling changed the tower.");
        if (capture) await CaptureRoomGallery();
        if (DisplayServer.GetName() != "headless" && OS.GetCmdlineUserArgs().Contains("--office-variant-captures"))
            await SaveOfficeVariantGalleries();
        int roomCount = World.Rooms.Count, floors = World.Floors.Count;
        if (DisplayServer.GetName() != "headless" && OS.GetCmdlineUserArgs().Contains("--broadcast-office-captures"))
        {
            await SaveBroadcastOfficeGallery();
            await CaptureBroadcastDistrict();
        }
        StartDistrict(new(DistrictScenario.Furnished));
        _runner.SetSpeed(0);
        Session.Advance(9 * 3600 - Session.ClockOriginSeconds);
        FramePlacement(18, 7);
        await Draw("local-morning");
        Canvas.VerifyOccupantAnchors();
        var workers = Session.RoomPresentations.Values
            .Where(view => Catalog.Get(view.Room.DefinitionId).Local?.Role == "Office")
            .SelectMany(view => view.Occupants).Where(actor => actor.Role == "Worker").ToArray();
        var desks = workers.Select(actor => Canvas.PersonScreenPosition(actor.Id)).ToArray();
        Check(workers.Length != 0 && !desks.Contains(null) && desks.Distinct().Count() == workers.Length,
            "Missing or overlapping local office workers.");
        GD.Print($"LOCAL_ART_PASS: {LocalRoomCatalog.All.Count} interiors and {workers.Length} occupied office posts.");
        GD.Print($"ROOMS_SMOKE_PASS: {Catalog.Definitions.Count} definitions, {roomCount} rooms, " +
            $"{World.SiteWidth} bays, {floors} floors. Presence, queues, layout, pause, clock and save isolation.");
    }

    private void VerifyRoomSprites(Action<bool, string> check)
    {
        var summary = RoomSprites.ValidateCatalog(Catalog);
        GD.Print("ROOM_MOTION_PASS: " + RoomSprites.ValidateMotion(Catalog));
        Canvas.VerifyHotelFrames(check);
        var sheets = new HashSet<Texture2D>();
        int suites = 0, leisureRooms = 0, serviceRooms = 0, decorRooms = 0;
        var original = Session;
        try
        {
            foreach (var d in Catalog.Definitions)
            {
                // Build every exportable design abroad. Its interior still belongs to the origin city.
                string city = d.Local switch
                {
                    { Worldwide: true, Country: "Japan" } => "seoul",
                    { Worldwide: true } => "tokyo",
                    { } local => local.OriginId,
                    _ => d.Id == "dock" ? "hawaii" : "tokyo"
                };
                Session = new GameSession(Catalog, _rules, _locations, city,
                    d.Local != null ? "central" : d.Id == "dock" ? "waterfront" : "transit", sandbox: true);
                check(Session.BuildRoom("lobby", 0, 0).Success, "Sprite fixture lobby");
                int floor = d.Id is "subway" or "parking" or "pneumatic-waste-hub" ? -d.Height :
                    d.Id is "waste-chute-inlet" or "lift-machinery-room" ? 1 : 0;
                if (d.Id=="waste-chute-inlet") check(Session.BuildRoom("waste",10,0).Success,"Collection fixture");
                for (int step = 1; step <= (floor < 0 ? -floor : floor + d.Height - 1); step++)
                {
                    int level = floor < 0 ? -step : step;
                    check(Session.BuildFloorSpan(level, 0, 40).Success &&
                        Session.Transport.BuildStair(level < 0 ? level : level - 1, 5, _rules.StairCostMinor).Success,
                        $"Sprite fixture floor {level} for {d.Id}");
                }
                if (d.Id=="lift-machinery-room")
                    check(Session.Transport.InstallBank(new(1,16,0,1,[0,1])).Success,"Machinery fixture");
                var built = Session.BuildRoom(d.Id, 10, floor);
                check(built.Success, $"{d.Id}: {built.Message}");
                var placed = Session.RoomActivity()[built.EntityId!.Value];
                if (d.Office != null || d.Service is { IsLegacy: false } || d.Leisure != null || DecorCatalog.IsSmallRoom(d.Id))
                    check(placed is { State: "construction", Present: 0 }, "Live fit-out " + d.Id);
                if (d.Leisure != null) leisureRooms++;
                if (d.Service != null) serviceRooms++;
                if (DecorCatalog.IsRoom(d.Id)) decorRooms++;
                if (d.Utility!=null || d.Office != null || d.Service != null || d.Leisure != null) Session.Advance(60);
                var view = Session.PresentationFor(built.EntityId!.Value);
                check(view.LiveActivity == Session.RoomActivity()[view.Room.Id] &&
                    view.LiveActivity.Present == 0, "Room presence before arrival " + d.Id);
                if (d.Id == "office-media-duplex") VerifyBroadcastOfficeSprites(d, view, check);
                else if (d.Office != null)
                {
                    Canvas.VerifyOfficeVariants(d, view, check);
                    suites++;
                }
                if (IsHousing(d)) check(view.Profile.Activity == RoomActivityPolicy.Household && view.Profile.Vacancy ==
                    (d.Operations.Model == "Home" ? RoomVacancyPolicy.Lease : RoomVacancyPolicy.Ownership),
                    "Housing visual policy " + d.Id);

                var preview = Canvas.RoomPreview(d);
                var live = Canvas.RoomArtwork(view);
                check(preview.GetWidth() == d.Width * 27 - 3 && preview.GetHeight() == d.Height * 64 - 8
                    && live.GetSize() == preview.GetSize(), "Sprite geometry " + d.Id);
                check(preview == Canvas.RoomPreview(d) && live == Canvas.RoomArtwork(view), "Unshared " + d.Id);
                if (d.Local != null)
                    check(preview == live && !sheets.Contains(((AtlasTexture)live).Atlas), "Unique local interior " + d.Id);
                sheets.Add(((AtlasTexture)preview).Atlas);
                sheets.Add(((AtlasTexture)live).Atlas);
            }
        }
        finally { Session = original; }
        check(suites == 23, $"Expected 23 offices with ten variants, found {suites}.");
        GD.Print("OFFICE_VARIANTS_PASS: 23 office types, 230 distinct placements and matching catalogue previews.");

        // Two non-adjacent open lockers must share the base without opening the middle one.
        var lockers = Catalog.Get("parcel-lockers").Service!;
        Texture2D Occupied(int mask) => ServiceArt.Interior(lockers, 0, "some", 0, 0, mask);
        var pair = Occupied(0b101);
        check(pair == Occupied(0b101) && pair != Occupied(0b001) && pair.GetSize() == Occupied(0).GetSize(),
            "Locker occupancy was uncached or lost its slot mask.");
        if (DisplayServer.GetName() != "headless")
        {
            const string variant = "tower-some-staff0-jobs0-0";
            using var expected = RoomSprites.GetImage(lockers.Id, variant);
            foreach (int slot in new[] { 0, 2 })
            {
                using var layer = RoomSprites.GetImage(lockers.Id, $"{variant}-slot{slot}");
                expected.BlendRect(layer, new Rect2I(Vector2I.Zero, layer.GetSize()), Vector2I.Zero);
            }
            using var actual = pair.GetImage();
            check(actual.GetData().AsSpan().SequenceEqual(expected.GetData()), "Locker sprite composition");
        }

        long bytes = sheets.Sum(s => 4L * s.GetWidth() * s.GetHeight());
        check(suites > 0 && leisureRooms > 0 && serviceRooms > 0 && decorRooms > 0, "Missing installed room pack");
        GD.Print($"LIVE_ROOM_ART_PASS {suites + 2} office, {leisureRooms} leisure, {serviceRooms} service and {decorRooms} decor designs.");
        GD.Print($"ROOM_SPRITES: {summary} Preview and live samples use {sheets.Count} shared sheets ({bytes / 1048576d:F1} MiB RGBA8).");
    }
}

public partial class TowerCanvas
{
    internal void VerifyHotelFrames(Action<bool, string> check)
    {
        int frames = 0, beds = 0;
        var sheets = new HashSet<Texture2D>();
        foreach (var hotel in HotelCatalog.All)
        {
            string[] keys = hotel.IsService
                ? ["day-0", "night-0", "work-0", "work-1", "work-2", "work-3"]
                : ["day-0", "night-0", "reserved", "stay-day", "stay-night", "dirty", "turnover"];
            var size = new Vector2(hotel.Width * Bay - 3, hotel.Height * Story - 8);
            var areas = new HashSet<Rect2>();
            foreach (var key in keys)
            {
                var cell = (AtlasTexture)RoomSprites.Get(hotel.Id, key);
                check(cell.GetSize() == size && areas.Add(cell.Region), $"Hotel cell geometry {hotel.Id}/{key}");
                sheets.Add(cell.Atlas);
                frames++;
            }
            if (hotel.IsService) continue;
            var plan = HotelPlanFor(hotel);
            check(plan.Stair.HasValue == (hotel.Height == 2), "Hotel internal stair " + hotel.Id);
            foreach (var posts in new[] { plan.Day, plan.Beds })
            {
                var positions = new HashSet<(int X, int Level, int Lift)>();
                foreach (var p in posts)
                {
                    check(p.X >= 8 && p.X <= size.X - 8 && p.Level >= 0 && p.Level < hotel.Height &&
                        positions.Add((p.X, p.Level, p.Lift)), "Shared or off-site guest anchor " + hotel.Id);
                    string level = hotel.LevelsBottomFirst[p.Level];
                    int column = Math.Clamp((p.X - 2) * level.Length / ((int)size.X - 4), 0, level.Length - 1);
                    if (hotel.Id == HotelCatalog.Sky)
                    {
                        column = 0;
                        while (column + 1 < level.Length && SkyEdges[column + 1] <= p.X) column++;
                        check(p.Level == 0 || (p.X + 2) / Bay is not (1 or 2), "Guest in upper salon opening");
                    }
                    check(level[column] is not ('U' or '-'), "Guest anchor in stair or void " + hotel.Id);
                }
                check(posts == plan.Beds ? posts.Length == hotel.Guests : posts.Length >= hotel.Guests,
                    "Missing guest posts " + hotel.Id);
            }
            beds += plan.Beds.Length;
        }
        check(sheets.Count == 32 && frames == 216, "Missing independent Hotel sheets or states.");
        GD.Print($"HOTEL_SPRITES_PASS: {sheets.Count} designs, {frames} frames and {beds} matched day/night guest spaces.");
    }
}
