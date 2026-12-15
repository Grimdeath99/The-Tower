using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyDecor()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--decor-captures") && DisplayServer.GetName() != "headless";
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
        CheckCards(DecorCatalog.Rooms);
        Check(DecorCatalog.Rooms.Sum(d => d.Seats) == 55 && DecorCatalog.Rooms.Sum(d => d.Capacity) == 166,
            "Room seating totals");
        for (int i = 1; i <= 4; i++) { Group(i); Check(_roomList.GetChildCount() == 6, "Room group"); }
        Group(5);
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
        Card("starlight-atrium").EmitSignal(BaseButton.SignalName.Pressed);
        Check(ActiveTool == "select", "Rank gate");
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
        ShowBuildCategory(DiningCategory);
        Check(_roomList.GetChildCount() == 32 && !_decorTabs.IsVisibleInTree(), "Dining isolation");
        if (capture) await ProfileDecor();
        GD.Print("DECOR_SMOKE_PASS: 24 rooms, 48 pieces, groups, rank, placement, seating, layer selection, removal, undo and save replay.");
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
