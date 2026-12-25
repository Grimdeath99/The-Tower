using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyDecor()
    {
        bool profile = OS.GetCmdlineUserArgs().Contains("--decor-captures");
        bool capture = (profile || OS.GetCmdlineUserArgs().Contains("--small-decor-captures")) && DisplayServer.GetName() != "headless";
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Decor: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string name)
        {
            if (!capture) return;
            _sidebarScroll.ScrollVertical = 0;
            Refresh();
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/decor-{name}.png") == Error.Ok, name);
        }
        void Search(string query)
        {
            _search.Text = query;
            _search.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        Button Card(string id) => _roomList.GetNode<Button>(id);
        void Group(int index)
        {
            _decorGroup.Select(index);
            _decorGroup.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }
        void CheckCards(IEnumerable<DecorDesign> expected)
        {
            Check(_roomList.GetChildCount() == expected.Count(), $"Unexpected count {_roomList.GetChildCount()}");
            foreach (var d in expected)
            {
                var labels = Card(d.Id).FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text);
                var text = string.Join(" ", labels);
                Check(Card(d.Id).FindChild("Interior", true, false) is TextureRect { Texture: not null }
                    && text.Contains(d.Name) && text.Contains(ExactMoney(d.CostMinor)) && text.Contains(ExactMoney(d.UpkeepMinor))
                    && text.Contains($"rank {d.Rank}", StringComparison.OrdinalIgnoreCase), d.Name + " card " + text);
            }
        }
        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        var original = Session.Serialize();
        await ClickPlacementControl(_sidebarChoices["Decor"].Row);
        var singles = DecorCatalog.Rooms.Where(d => d.Group == "1 Bay").ToArray();
        var doubles = DecorCatalog.Rooms.Where(d => d.Group == "2 Bays").ToArray();
        Check(singles.Length == 12 && doubles.Length == 6 &&
            singles.Sum(d => d.Seats) == 3 && singles.Sum(d => d.Capacity) == 13 &&
            DecorCatalog.Rooms.Sum(d => d.Seats) == 63 && DecorCatalog.Rooms.Sum(d => d.Capacity) == 193,
            "Room seating totals");
        Check(_decorGroup.GetItemText(1) == "1 × 1 Rooms" && _decorGroup.GetItemText(2) == "2 × 1 Rooms", "Size filters");
        var all = singles.Concat(doubles).Concat(DecorCatalog.Rooms.Take(24)).ToArray();
        Check(all.Select(d => d.Id).Distinct().Count() == 42, "Repeated catalogue ID");
        var allIds = ThemedRooms.Where(r => r.Role == "Decor room").Select(r => r.Id).Concat(all.Select(r => r.Id)).ToArray();
        for (int page = 0; page * DecorPageSize < allIds.Length; page++)
        {
            if (page > 0) _decorNext.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString())
                .SequenceEqual(allIds.Skip(page * DecorPageSize).Take(DecorPageSize)), "Decor page " + page);
        }
        Check(_decorNext.Disabled && !_decorPrevious.Disabled, "All rooms page bounds");
        Group(1);
        CheckCards(singles.Take(6));
        await ClickPlacementControl(_decorNext);
        CheckCards(singles.Skip(6));
        Check(_decorPage == 1 && _decorNext.Disabled, "One-bay second page");
        await ClickPlacementControl(_decorPrevious);
        CheckCards(singles.Take(6));
        Group(2);
        CheckCards(doubles);
        Check(!_decorPager.Visible, "Single page for double rooms");
        for (int i = 3; i <= 6; i++) { Group(i); Check(_roomList.GetChildCount() == 6, "Room group"); }
        Group(7);
        Check(_roomList.GetChildren().OfType<Button>().All(b => Catalog.Get(b.Name.ToString()).Local?.Role == "Decor room"), "Local decor");
        Group(8);
        Check(Card("atrium") != null && Card("billboard") != null, "Original tools");
        await ClickPlacementControl(_decorPieces);
        CheckCards(DecorCatalog.Pieces);
        for (int i = 1; i <= 6; i++) { Group(i); Check(_roomList.GetChildCount() == 8, "Piece group"); }
        Group(0);
        Search("oak bench");
        Check(_roomList.GetChildCount() == 1 && Card("oak-bench").Visible, "Piece search");
        Check(Session.Serialize() == original, "Browsing mutated the game");
        StartSite(false);
        ShowBuildCategory("Decor");
        Search("starlight");
        Card("starlight-atrium").EmitSignal(BaseButton.SignalName.Pressed);
        Check(ActiveTool == "select", "Rank gate");
        Search("");
        Build(Session.BuildLobby(0, 0, 14, 1));
        FramePlacement(8, 0);
        await ClickPlacementControl(_decorPieces);
        Search("oak bench");
        await ClickPlacementControl(Card("oak-bench"));
        var cash = World.CashMinor;
        Check(ActiveTool == "piece" && !PreviewAt(0, 0).Success && PreviewAt(7, 0).Success, "Piece preview");
        await PointerClick(7, 0);
        Check(ActiveTool == "piece" && SelectedPieceId != null && World.CashMinor == cash - DecorCatalog.BenchCostMinor,
            "Repeated piece tool and single charge");
        await PointerClick(7, 0);
        Check(Session.DecorPieces.Count == 1, "Double placement");
        await ClickPlacementControl(_decorRooms);
        Check(ActiveTool == "select", "Switching tabs did not cancel");
        ClickAt(7, 0);
        Check(_pieceTools.IsVisibleInTree(), "Piece inspection");
        _pieceRemove.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_pieceConfirm.Visible, "Salvage confirmation");
        _pieceConfirm.Hide();
        _pieceConfirm.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
        Check(Session.DecorPieces.Count == 0, "Remove piece");
        UndoDecor();
        Check(Session.DecorPieces.Count == 1 && World.CashMinor == cash - DecorCatalog.BenchCostMinor, "Piece undo");

        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 0, 14, 3));
        for (int floor = 1; floor <= 5; floor++) Build(Session.BuildFloorSpan(floor, floor < 3 ? 14 : 0, 40));
        for (int floor = 0; floor < 5; floor++) Build(Session.Transport.BuildStair(floor, 14, _rules.StairCostMinor));
        ResetSessionView();
        ShowBuildCategory("Decor");
        FramePlacement(19, 1);
        Search("koi");
        await ClickPlacementControl(Card("koi-garden"));
        Check(ActiveTool == "room" && PreviewAt(16, 0).Success, "Tall room preview");
        await PointerClick(16, 0);
        var garden = RoomAt(21, 1);
        Check(garden?.DefinitionId == "koi-garden" && !PreviewAt(18, 1).Success, "Upper level clearance");
        var before = Session.Serialize();
        SetTool("demolish");
        await PointerClick(18, 1);
        Check(RoomAt(18, 0) == null && CanUndoRoom, "Demolition from top level");
        UndoDecor();
        Check(Session.Serialize() == before && RoomAt(21, 1)?.Id == garden!.Id, "Room undo");

        foreach (var (id, x, f) in new (string, int, int)[] {
            ("palm-conservatory",22,0), ("window-nook",29,0), ("office",32,0),
            ("reading-lounge",29,1), ("office",33,1), ("print-gallery",29,2),
            ("office",33,2), ("coral-gallery",16,2), ("office",0,3), ("office",5,3),
            ("pocket-garden",10,3), ("sky-library",0,4), ("planet-gallery",7,4),
            ("starlight-atrium",22,3), ("office",30,3), ("office",30,4), ("office",30,5)
        }) Build(Session.BuildRoom(id,x,f));
        foreach (var (id,x,f) in new (string,int,int)[] {
            ("atrium-palm",4,0), ("lobby-runner",6,0), ("oak-bench",6,0),
            ("cascade-chandelier",6,2), ("indoor-fountain",9,0), ("lobby-aquarium",11,0),
            ("direction-arrow",2,1), ("hanging-ivy",12,2)
        }) Build(Session.BuildPiece(id,x,f));
        Session.Advance(21 * 60);
        var roundtrip = GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());
        Check(roundtrip.DecorPieces.Count == 8 && roundtrip.Serialize() == Session.Serialize(), "Furnished reload");
        Canvas.ChangeZoom(1.38f / Canvas.Zoom);
        FramePlacement(16, 1);
        SetTool("select");
        ClickAt(17, 0);
        ShowBuildCategory("Decor");
        await Capture("rooms");
        await ClickPlacementControl(_decorPieces);
        Canvas.ChangeZoom(2.1f / Canvas.Zoom);
        FramePlacement(8, 1);
        ClickAt(6, 0);
        Check(SelectedPieceId != null, "Layer pick");
        var picked = SelectedPieceId;
        ClickAt(6, 0);
        Check(SelectedPieceId != picked && SelectedPieceId != null, "Layer cycling");
        await Capture("pieces");
        if (capture) Check(DecorArt.SaveGallery("res://artifacts/decor-gallery.png") == Error.Ok, "Gallery");
        // Use the ordinary build commands and the two-way routes of an occupied
        // district. No preview actor enters the tower or its attendance ledger.
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 0, 24, 1));
        Build(Session.BuildRoom("utility-room", 24, 0));
        for (int level = 1; level <= 3; level++)
        {
            Build(Session.BuildFloorSpan(level, 0, 28));
            foreach (int x in new[] { 8 - PlacementWidth("stair"), 20 })
                Build(Session.Transport.BuildStair(level - 1, x, _rules.StairCostMinor));
        }
        foreach (int level in new[] { 1, 2 })
        foreach (int x in new[] { 1, 22 }) Build(Session.BuildRoom("office", x, level));
        foreach (int x in new[] { 0, 5, 10, 15, 20 }) Build(Session.BuildRoom("office", x, 3));
        Build(Session.BuildPiece("fern-stand", 10, 0));
        Build(Session.BuildPiece("oak-bench", 16, 0));
        ResetSessionView();
        ShowBuildCategory("Decor");
        FramePlacement(14, 1);
        Group(2);
        await ClickPlacementControl(Card("fern-bench"));
        long start = World.CashMinor;
        await PointerClick(8, 2);
        var bench = RoomAt(8, 2)!;
        Check(bench?.DefinitionId == "fern-bench" && RoomAt(9, 2)?.Id == bench.Id &&
            ActiveTool == "room" && World.CashMinor == start - doubles[0].CostMinor &&
            Session.PresentationFor(bench.Id).State == RoomVisualState.Construction, "Fern Bench construction");
        Check(!PreviewAt(7, 2).Success && RoomAt(7, 2) == null, "Reject second bay overlap");
        for (int i = 1; i < doubles.Length; i++) Build(Session.BuildRoom(doubles[i].Id, 8 + 2 * i, 2));
        for (int i = 1; i < singles.Length; i++) Build(Session.BuildRoom(singles[i].Id, 8 + i, 1));
        Group(1);
        await ClickPlacementControl(Card("bonsai-nook"));
        long initial = World.CashMinor;
        await PointerClick(8, 1);
        Check(ActiveTool == "room" && ActiveDefinition == "bonsai-nook" && World.CashMinor == initial - singles[0].CostMinor &&
            RoomAt(8, 1)?.DefinitionId == "bonsai-nook" && !PreviewAt(8, 1).Success, "One-bay placement and tool");
        Check(Enumerable.Range(8, 12).Select(x => RoomAt(x, 1)!.Id).Distinct().Count() == 12, "Independent 1 × 1 IDs");
        SetTool("select");
        ClickAt(9, 2);
        Check(SelectedId == bench!.Id && _decorGroup.Selected == 2 && Card("fern-bench").IsInsideTree(),
            "Opening the second bay must reveal the parent room");
        var beforeRemoval = Session.Serialize();
        SetTool("demolish");
        await PointerClick(9, 2);
        Check(CanUndoRoom && RoomAt(8, 2) == null && RoomAt(9, 2) == null &&
            RoomAt(10, 2)?.DefinitionId == "map-gallery", "Removing a two-bay room from its right bay");
        SetTool("select");
        ClickAt(19, 1);
        Check(SelectedId == RoomAt(19, 1)?.Id && _decorGroup.Selected == 1 && _decorPage == 1 &&
            Card("velvet-seat").IsInsideTree(), "Board selection must reveal Velvet Seat");
        _copyDecor.EmitSignal(BaseButton.SignalName.Pressed);
        Check(ActiveTool == "room" && ActiveDefinition == "velvet-seat" && _decorPage == 1, "Copy from inspector");
        var afterRemoval = Session.Serialize();
        _runner.SetSpeed(1);
        Card("velvet-seat").FindChild("Preview", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        Check(_smallPreview.Visible && SimulationPaused, "Card preview pauses the district");
        foreach (var state in new[] { "quiet", "some", "busy", "closed", "construction" })
        {
            SetSmallDecorState(state);
            foreach (var d in singles.Concat(doubles))
            for (int phase = 0; phase < 4; phase++)
                Check(DecorArt.Preview(d.Id, state, phase).GetSize() == new Vector2(40 * d.Width, 48), d.Name + " " + state);
        }
        SetSmallDecorState("busy");
        _smallStep.EmitSignal(BaseButton.SignalName.Pressed);
        Check(!_smallPlaying && _smallFrame == 1, "Manual preview frame");
        _smallPreview.Hide();
        Check(_runner.Speed == 1 && Session.Serialize() == afterRemoval, "Preview changed simulation state");
        _runner.SetSpeed(0);
        await ClickPlacementControl(_decorPieces);
        Search("oak bench");
        await ClickPlacementControl(_decorRooms);
        Check(_decorPage == 1 && _decorGroup.Selected == 1 && _search.Text.Length == 0 &&
            ActiveTool == "room" && ActiveDefinition == "velvet-seat" && Card("velvet-seat").ButtonPressed &&
            !_smallPlaying && _smallState == "busy" && _smallFrame == 1 && CanUndoRoom,
            "Pieces changed room selection, preview controls or undo history");
        UndoDecor();
        Check(Session.Serialize() == beforeRemoval, "Small room undo affected a neighbor or a worker");
        Session.Advance(GameSession.DecorFittingSeconds / 2);
        var fittingSnapshot = Session.Serialize();
        Session = GameSession.Deserialize(Catalog, _rules, _locations, fittingSnapshot);
        Check(fittingSnapshot == Session.Serialize() && Session.DecorFittingProgress(RoomAt(8, 2)!) == .5, "Restored build progress");
        Canvas.ChangeZoom(2.35f / Canvas.Zoom);
        FramePlacement(14, 1);
        ClickAt(8, 1);
        await Capture("small-construction");
        Session.Advance(10 * 60);
        // Keep the liveliest real break in the morning. The public rooms do
        // not create a single visitor on their own.
        int peak = -1;
        string? sample = null;
        for (int step = 0; step < 48; step++)
        {
            Session.Advance(15);
            int viewers = Session.People.Count(p => Session.DecorMarkerFor(p.Id) is { PieceId: null });
            if (viewers <= peak) continue;
            peak = viewers;
            sample = Session.Serialize();
        }
        Check(peak > 0, "No office worker visited the completed small rooms");
        Session = GameSession.Deserialize(Catalog, _rules, _locations, sample!);
        Check(Session.Serialize() == sample, "Live small room reload");
        ClickAt(8, 1);
        await Capture("small-page-1");
        ClickAt(14, 1);
        await Capture("small-page-2");
        ClickAt(8, 2);
        await Capture("small-double");
        ClickAt(12, 2);
        _smallPlaying = true;
        OpenSmallDecorPreview(DecorCatalog.Get("sunset-sofa"));
        SetSmallDecorState("busy");
        AdvanceSmallDecorPreview(.5);
        await Capture("small-preview");
        _smallPreview.Hide();
        Check(Session.Serialize() == sample, "Sample and tower visitors mixed");
        if (capture) Check(DecorArt.SaveSmallGallery("res://artifacts/decor-small-gallery.png") == Error.Ok, "Small room gallery");
        GD.Print($"SMALL_DECOR_PASS: pages, 18 new room interiors, 360 preview checks, repeat placement, copying, two-bay removal, preview, undo, reload and {peak} simultaneous visitors.");
        ShowBuildCategory(DiningCategory);
        Check(_roomList.GetChildCount() == 32 + ThemedRooms.Count(r => r.Role is "Café" or "Restaurant") && !_decorTabs.IsVisibleInTree(), "Dining isolation");
        if (capture && profile) await ProfileDecor();
        GD.Print("DECOR_SMOKE_PASS: 42 rooms, 48 pieces, groups, rank, placement, seating, layer selection, removal, undo and save replay.");
    }

    // Exercise the same physical breaks at both speeds, with and without drawing
    // the real cutaway. The fixed simulation delta stays independent of frame time.
    private async Task ProfileDecor()
    {
        var initial = MorningDistrictScenario.Create(Catalog, _rules, _locations);
        foreach (var (id, x) in new[] { ("reading-lounge", 36), ("pocket-garden", 40), ("print-gallery", 44) })
            if (!initial.BuildRoom(id, x, 0).Success) throw new InvalidOperationException(id);
        foreach (int x in new[] { 11, 17, 23 })
            if (!initial.BuildPiece("oak-bench", x, 0).Success) throw new InvalidOperationException("Benchmark bench");
        string snapshot = initial.Serialize();
        string? reference = null;
        bool automatic = IsProcessing();
        var clock = _runner;
        var district = Session;
        try
        {
            SetProcess(false);
            Session = initial;
            ResetSessionView();
            FramePlacement(31, 2);
            foreach (int speed in new[] { 1, 4 })
            foreach (bool draw in new[] { false, true })
            {
                Session = GameSession.Deserialize(Catalog, _rules, _locations, snapshot);
                _runner = new FixedStepRunner(_rules);
                _runner.SetSpeed(speed);
                int frames = 1200 * 30 / (speed * _rules.GameSecondsPerRealSecond);
                var timer = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < frames; i++)
                {
                    _runner.Advance(1d / 30, Session.Step);
                    if (!draw) continue;
                    Canvas.QueueRedraw();
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                }
                timer.Stop();
                var result = Session.Serialize();
                reference ??= result;
                if (Session.Tick - initial.Tick != 1200 || reference != result)
                    throw new InvalidOperationException("Decor state changed with rendering or speed.");
                GD.Print($"DECOR_PROFILE {speed}x draw={draw} frames={frames} rooms={World.Rooms.Count} " +
                    $"people={Session.PhysicalPopulation} steps=1200 wall={timer.ElapsedMilliseconds}ms");
            }
        }
        finally
        {
            _runner = clock;
            Session = district;
            SetProcess(automatic);
        }
    }
}
