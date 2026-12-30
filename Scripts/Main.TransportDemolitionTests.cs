using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // --construction-smoke --transit-smoke runs this in a fresh, paused tower.
    private async Task VerifyTransportDemolition()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Transport demolition: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Click(Button button)
        {
            await Layout();
            var point = button.GetGlobalTransformWithCanvas() * (button.Size / 2);
            if (button.GetViewport() is Window popup && popup != GetWindow()) point += popup.Position;
            Check(button.IsVisibleInTree() && !button.Disabled && GetViewportRect().HasPoint(point),
                $"Unavailable button {button.Text} at {point}.");
            GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton {
                    ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
            await Layout();
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--transit-captures") || DisplayServer.GetName() == "headless") return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/transit-{name}.png") == Error.Ok, "Capture " + name);
        }

        const int left = 6, lift = 17, stair = 11, escalator = 23, top = 5;
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, left, 30, 1));
        for (int floor = 1; floor <= top; floor++)
        {
            Build(Session.BuildFloorSpan(floor, left, 30));
            Build(Session.Transport.BuildStair(floor - 1, stair, _rules.StairCostMinor));
            Build(Session.Transport.BuildEscalator(floor - 1, escalator, 1, _rules.EscalatorCostMinor));
        }
        Build(Session.BuildRoom("office-global-hq", left, 1));
        Build(Session.Transport.InstallBank(DraftBank(new("elevator", lift, 0, top)), _rules.ElevatorCostMinor));
        Session.Advance(61);
        ResetSessionView();
        _runner.SetSpeed(0);
        Canvas.ChangeZoom(1.35f / Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X * .53f, Canvas.Size.Y * .49f) - Canvas.CellCenter(lift, 3));
        _statusPanel.Hide();
        await Click(_toolButtons["demolish"]);
        Check(ActiveTool == "demolish" && _toolButtons["demolish"].ButtonPressed, "Hammer did not latch.");
        var rooms = World.Rooms.ToArray();
        var floors = Enumerable.Range(0, top + 1).Select(World.FloorMask).ToArray();
        long cash = World.CashMinor, tick = Session.Tick;
        int ledger = World.Ledger.Count;

        async Task Remove(int x, int floor, string type, bool capture = false)
        {
            Check(RoomAt(x, floor)?.DefinitionId == "office-global-hq", $"No room behind {type}.");
            string unchanged = Session.Serialize();
            await PointerMove(x, floor);
            if (capture) await Capture("hover");
            await PointerClick(x, floor);
            Check(_demolitionConfirm.Visible && _pendingDemolition == null && unchanged == Session.Serialize(),
                $"{type} click should only open a transport confirmation.");
            if (capture) await Capture("confirm");
            await Click(_demolitionConfirm.GetCancelButton());
            Check(!_demolitionConfirm.Visible && unchanged == Session.Serialize(), $"Cancelling {type} changed the tower.");
            await PointerClick(x, floor);
            await Click(_demolitionConfirm.GetOkButton());
            Check(!_demolitionConfirm.Visible && rooms.SequenceEqual(World.Rooms)
                && floors.SequenceEqual(Enumerable.Range(0, top + 1).Select(World.FloorMask))
                && World.CashMinor == cash && World.Ledger.Count == ledger && Session.Tick == tick,
                $"{type} removal changed a room, slab, cash balance, ledger or clock.");
        }

        // All three occupy the same five-floor office. The hammer must pick the transport in front.
        await Remove(lift, 3, "elevator", capture: true);
        Check(Session.Transport.Banks.Count == 0 && !Session.Transport.Cars.Any()
            && Session.Transport.Stairs.Count == 2 * top, "Elevator cars survived or another link was lost.");
        await Remove(stair + 2, 2, "stair");
        Check(Session.Transport.Stairs.Count == 2 * top - 1 &&
            !Session.Transport.Stairs.Any(s => s.X == stair && s.LowerFloor == 2), "Wrong flight at shared landing.");
        await Remove(escalator + 1, top, "escalator");
        Check(Session.Transport.Stairs.Count == 2 * top - 2 &&
            !Session.Transport.Stairs.Any(s => s.X == escalator && s.LowerFloor == top - 1), "Upper landing missed escalator.");
        string saved = Session.Serialize();
        Check(GameSession.Deserialize(Catalog, _rules, _locations, saved).Serialize() == saved,
            "Transport or room state changed on reload.");
        // A replaced bank can reuse both the ID and the footprint. A stale
        // confirmation must never remove that replacement.
        var replacement = DraftBank(new("elevator", lift, 0, top));
        Build(Session.Transport.InstallBank(replacement));
        Check(InspectTransportAt(lift, 2), "Inspect replacement bank");
        OpenLiftManagement(replacement.Id, configureBank: true);
        await Click(_lmRemoveBank);
        Check(!LiftManagementOpen && _pendingTransportDemolition?.Offer.BankId == replacement.Id,
            "Bank editor did not open the demolition review");
        await Click(_demolitionConfirm.GetCancelButton());
        Check(ElevatorAt(lift, 2) != null && SelectedBankId == replacement.Id, "Cancel bank removal");
        await Layout();
        await ClickPlacementControl(_demolishSelection);
        Check(_pendingTransportDemolition?.Offer.BankId == replacement.Id, "Inspector bank removal missing");
        Build(Session.Transport.RemoveBank(replacement.Id));
        Build(Session.Transport.InstallBank(replacement));
        await Click(_demolitionConfirm.GetOkButton());
        Check(ElevatorAt(lift, 2) != null, "Old confirmation removed replacement bank");
        await ClickPlacementControl(_demolishSelection);
        await Click(_demolitionConfirm.GetOkButton());
        Check(ElevatorAt(lift, 2) == null && SelectedBankId == null, "Bank inspector removal or selection");

        Check(InspectTransportAt(stair, 0), "Inspect stairs");
        await Layout();
        await ClickPlacementControl(_demolishSelection);
        Check(_pendingTransportDemolition?.Offer is { BankId: null, Lower: 0 }, "Inspector flight removal missing");
        await Click(_demolitionConfirm.GetOkButton());
        Check(SelectedConnection == null && ConnectionAt(stair, 0) == null &&
            ConnectionAt(stair, 1)?.LowerFloor == 1 && rooms.SequenceEqual(World.Rooms), "Inspector removed wrong flight");
        GD.Print("TRANSPORT_DEMOLITION_PASS: hammer, inspector, cancellation, stale offers, full shaft, stacked stairs, escalator landing, office and floor preservation, ledger and reload.");
    }
}
