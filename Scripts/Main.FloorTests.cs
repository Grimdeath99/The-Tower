using Godot;
using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Inject through the running viewport, including GUI hit testing and the captured mouse release.
    private async Task VerifyFloorDragging()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Floor input: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        async Task At(Vector2 point, bool down, MouseButton button = MouseButton.Left)
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Pressed = down,
                Position = point, ButtonMask = down && button == MouseButton.Left ? MouseButtonMask.Left : 0 }, true);
            await Frame();
        }
        async Task Fresh(bool sandbox = false)
        {
            Session = new GameSession(Catalog, _rules, _locations, sandbox: sandbox);
            Build(Session.BuildLobby(0, 0, 6, 1));
            ResetSessionView();
            _runner.SetSpeed(0);
            SetTool("floor");
            Canvas.ChangeZoom(.82f);
            FramePlacement(15, 1);
            await Frame();
        }
        async Task Start(int x, int floor)
        {
            await PointerMove(x, floor);
            await PointerButton(x, floor, true);
            Check(Canvas.HasFloorDrag, $"press did not anchor bay {x} on level {floor}");
        }
        static System.Numerics.BigInteger Span(int first, int end) => ConstructionWorld.SpanMask(first, end);

        await Fresh();
        SetTool("select");
        ShowRoomsPalette();
        await Frame(); await Frame();
        var button = _toolButtons["floor"].GetGlobalRect().GetCenter();
        await At(button, true); await At(button, false);
        Check(ActiveTool == "floor", "Build / Rooms / Floor was not reachable");
        var cash = World.CashMinor;
        var before = Session.Serialize();
        await Start(2, 1); await PointerMove(6, 1);
        var preview = Canvas.CurrentFloorProposal();
        Check(preview is { Floor: 1, First: 2, LastExclusive: 7, NewCount: 5 } && preview.Check.CostMinor == 78125,
            "inclusive grid selection or cost");
        Check(ReferenceEquals(preview, Canvas.CurrentFloorProposal()), "unchanged proposal was recalculated");
        Check(before == Session.Serialize(), "drag leaked into saved state");
        var duringDrag = System.IO.Path.Combine(_saveDirectory, "floor-mid-drag.json");
        Check(SaveTo(duringDrag) && GameSession.Deserialize(Catalog, _rules, _locations,
            VerticalDistrict.Core.Persistence.SaveFileStore.Load(duringDrag)).Serialize() == before, "saved a phantom preview");
        await PointerButton(6, 1, false);
        Check(World.FloorMask(1) == preview.Added && cash - World.CashMinor == preview.Check.CostMinor
            && World.Ledger.Count == 2 && !Canvas.HasFloorDrag && ActiveTool == "floor", "release didn't match quote exactly once");
        var a = Session.Serialize();
        await Fresh();
        await PointerDrag(6, 1, 2, 1);
        Check(a == Session.Serialize(), "reversed endpoints changed the transaction");
        await Fresh();
        await Start(9, 1); await PointerMove(15, 2); await PointerMove(6, -1);
        Check(Canvas.CurrentFloorProposal() is { Floor: 1, First: 6, LastExclusive: 10, NewCount: 4 }, "anchor crossing or level lock");
        await PointerButton(6, -1, false);
        Check(World.FloorMask(1) == Span(6, 10) && World.Floors.Count == 2, "vertical drift built a second level");
        await PointerDrag(7, 1, 4, 1); await PointerDrag(8, 1, 11, 1);
        Check(World.FloorMask(1) == Span(4, 12) && World.Ledger.Count == 4 &&
            World.Ledger.Skip(2).All(e => e.AmountMinor == -31250), "two-sided extension charged for already built bays");
        before = Session.Serialize();
        await PointerDrag(11, 1, 4, 1);
        Check(before == Session.Serialize(), "duplicate drag wrote the ledger or geometry");
        await PointerClick(15, 1);
        Check(World.FloorMask(1) == (Span(4, 12) | Span(15, 16)) && World.Ledger.Last().AmountMinor == -15625, "minimum click or isolated bay");
        GD.Print("FLOOR_A_F_PASS: tool button, pure saved preview, bidirectional span, reversal, vertical lock, extensions, click, no-op.");

        before = Session.Serialize();
        await Start(5, 2);
        GetViewport().PushInput(new InputEventKey { Pressed = true, Keycode = Key.Escape }, true);
        await PointerButton(9, 2, false);
        Check(!Canvas.HasFloorDrag && before == Session.Serialize(), "escape");
        SetTool("floor"); await Start(5, 2); SetTool("room", "office"); await PointerButton(9, 2, false);
        Check(before == Session.Serialize(), "switched tool committed");
        SetTool("floor"); await Start(5, 2); Canvas.Notification((int)NotificationApplicationFocusOut); await PointerButton(9, 2, false);
        Check(!Canvas.HasFloorDrag && before == Session.Serialize(), "focus loss");
        // At this zoom the panel covers valid, supported construction cells.
        Canvas.ChangeZoom(2.5f); FramePlacement(2, 2);
        var panelPoint = new Vector2(_propertyPhoto.GetGlobalRect().Position.X + 3, _propertyPhoto.GetGlobalRect().GetCenter().Y);
        int hiddenBay = Canvas.Cell(Canvas.GetGlobalTransformWithCanvas().AffineInverse() * panelPoint).X;
        Check(hiddenBay >= 5 && hiddenBay < 12 && World.QuoteFloorSpan(2, 5, hiddenBay + 1).Check.Success,
            "the HUD fixture must hide an otherwise valid floor selection");
        await Start(5, 2); await At(panelPoint, false);
        Canvas.ChangeZoom(1f / 2.5f); FramePlacement(15, 1);
        Check(!Canvas.HasFloorDrag && before == Session.Serialize(), "panel release");
        await Start(5, 2); await At(button, false);
        Check(!Canvas.HasFloorDrag && before == Session.Serialize(), "sidebar release");
        await Start(5, 2); await At(Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(9, 2), true, MouseButton.Right);
        await PointerButton(9, 2, false);
        Check(before == Session.Serialize(), "right click");
        SetTool("floor"); await Start(5, 2); await PointerMove(13, 2);
        Check(Canvas.CurrentFloorProposal().Unsupported == Span(12, 14), "unsupported cells missing from preview");
        await CaptureManagementView("floor-unsupported");
        await PointerButton(13, 2, false);
        await PointerDrag(4, 1, -1, 1);
        Check(before == Session.Serialize(), "unsupported or outside-plot drag was shortened");
        await Start(5, 2); await PointerMove(9, 2);
        Build(World.BuildFloorSpan(2, 6, 9));
        Check(Canvas.CurrentFloorProposal().NewCount == 2, "geometry change did not refresh the quote");
        await PointerButton(9, 2, false);
        Check(World.FloorMask(2) == Span(5, 10) && World.Ledger.Last().AmountMinor == -31250, "stale geometry double charged");
        await Start(5, 3); await PointerMove(9, 3);
        Check(Canvas.CurrentFloorProposal().Check.Success, "missing affordable proposal");
        Build(World.ApplyOperatingTransaction(15625 - World.CashMinor, Session.Tick, "Test.Expense", null, "Funds changed while held."));
        Check(!Canvas.CurrentFloorProposal().Check.Success, "funds change did not refresh quote");
        before = Session.Serialize();
        await PointerButton(9, 3, false);
        Check(before == Session.Serialize(), "unaffordable span was shortened or committed");
        GD.Print("FLOOR_G_I_PASS: Escape, secondary click, tool change, focus notification, HUD release, geometry/funds change and atomic rejection.");

        await Fresh();
        await Start(7, 1);
        Canvas.ChangeZoom(1.31f); Canvas.Pan(new Vector2(63, -32)); ApplyInterfaceTextSize(18);
        await Frame(); await Frame();
        var line = Canvas.GridCorner(10, -1);
        Check(Canvas.Cell(line) == (10, -1) && Canvas.Cell(line + new Vector2(-.02f, .02f)) == (9, -2)
            && Canvas.Cell(Canvas.GridCorner(0, 0) - new Vector2(.02f, 0)).X == -1, "negative/boundary conversion");
        await PointerMove(13, 3);
        Check(Canvas.CurrentFloorProposal() is { Floor: 1, First: 7, LastExclusive: 14 }, "camera moved the anchor");
        await PointerButton(13, 3, false);
        Check(World.FloorMask(1) == Span(7, 14), "zoom, pan, text scaling or drift moved the final span");
        ApplyInterfaceTextSize(15); await Frame(); await Frame();

        // A live lease, queue, rider, service assignment and two transport installations share this floor.
        var data = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/simulation.rules.json"))!;
        data["management"]!["serviceCleanThreshold"] = 100;
        data["management"]!["serviceRepairThreshold"] = 100;
        var busyRules = SimulationRules.Load(data.ToJsonString(), Catalog);
        Session = new GameSession(Catalog, busyRules, _locations, sandbox: true);
        Build(World.BuildFloorSpan(1, 0, 8)); Build(World.BuildFloorSpan(1, 22, 28));
        Build(Session.BuildRoom("lobby", 0, 0)); Build(Session.BuildRoom("service-room", 8, 0));
        var office = Session.BuildRoom("office", 0, 1); Build(office);
        Build(Session.Transport.InstallBank(new(1, 1, 0, 1, [0, 1], Capacity: 1, TravelTicksPerFloor: 32)));
        Build(Session.Transport.InstallBank(new(2, 6, 0, 1, [0, 1], ServiceOnly: true)));
        bool Busy() => Session.Transport.Metrics.Waiting > 0 && Session.Transport.Metrics.Riding > 0
            && Session.ServiceTasks.Any(t => t.WorkerPersonId.HasValue && t.Status is ServiceTaskStatus.Assigned
                or ServiceTaskStatus.Traveling or ServiceTaskStatus.InProgress);
        for (int i = 0; i < 1200 && !Busy(); i++) Session.Step();
        Check(Busy() && Session.TenantFor(office.EntityId!.Value) != null, "missing live commuters and service work");
        ResetSessionView(); SelectedId = office.EntityId; Refresh(); ShowRoomsPalette(); SetTool("floor");
        Canvas.ChangeZoom(.93f); FramePlacement(15, 1); await Frame(); await Frame();
        string Activity() => JsonSerializer.Serialize(new { World.Rooms, Session.People, Session.Operations, Session.Tenants,
            Session.ServiceTasks, Session.Transport.Banks, Session.Transport.Journeys });
        var busy = Activity();
        await Start(0, 1); await PointerMove(18, 1);
        Check(Canvas.CurrentFloorProposal() is { ExistingCount: 8, NewCount: 11 }, "occupied preview");
        await CaptureManagementView("floor-extend");
        await PointerButton(18, 1, false);
        Check(SelectedId == office.EntityId && Activity() == busy && World.FloorMask(1) == (Span(0, 19) | Span(22, 28)),
            "extension altered existing activity or silently filled a gap");
        Check(!Session.Transport.CanReach(0, 0, 1, 25), "route crossed missing floor");
        var saved = Session.Serialize();
        Session = GameSession.Deserialize(Catalog, busyRules, _locations, saved);
        Check(Session.Serialize() == saved && !Session.Transport.CanReach(0, 0, 1, 25), "save lost gap or access");
        await PointerDrag(22, 1, 18, 1);
        Check(World.Covers(1, 0, 28) && Session.Transport.CanReach(0, 0, 1, 25), "joined span did not invalidate routes");
        GD.Print("FLOOR_J_L_PASS: grid edges, camera and scaling, occupied extension with passengers and crew, gap save and route recovery.");

        await Fresh();
        Canvas.ResetView();
        await PointerDrag(0, 1, ConstructionWorld.LegacyWidth - 1, 1);
        Check(World.FloorMask(1) == Span(0, ConstructionWorld.LegacyWidth) && World.Ledger.Single(e => e.Category == "Construction.Floor").AmountMinor == -Catalog.FloorConstructionCostMinor,
            "the original frontage must remain visible and keep its existing price");
        await Fresh(true);
        foreach (int dir in new[] { -1, 1 })
        {
            int limit = dir == 1 ? ConstructionWorld.MaxFloor : ConstructionWorld.MinFloor;
            for (int level = dir; level != limit; level += dir) Build(World.BuildFloorSpan(level, 13, 18));
            FramePlacement(15, limit); await PointerDrag(13, limit, 17, limit);
            Check(World.FloorMask(limit) == Span(13, 18), "last allowed level " + limit);
            before = Session.Serialize(); await PointerDrag(13, limit + dir, 17, limit + dir);
            Check(Session.Serialize() == before, "exceeded floor limit " + limit);
        }
        await Fresh();
        BeginBlueprint();
        await PointerDrag(4, 1, 9, 1); await PointerDrag(13, 1, 8, 1); await PointerDrag(6, 1, 8, 1);
        Check(_draft.Count == 2 && World.FloorMask(1) == 0 && _draft.Sum(p => p.Cost) == 156250
            && _draftWorld!.World.FloorMask(1) == Span(4, 14), "blueprint stage/price");
        UndoBlueprint(); Check(_draftWorld!.World.FloorMask(1) == Span(4, 10), "undo");
        CommitBlueprint();
        Check(World.FloorMask(1) == Span(4, 10) && World.Ledger.Single(e => e.Category == "Construction.Floor").AmountMinor == -93750, "blueprint commit");
        GD.Print("FLOOR_DRAG_PASS: A through M, B10/249 boundary gestures and staged extension with undo and exact pricing.");
    }
}
