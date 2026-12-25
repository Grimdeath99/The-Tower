using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private bool HighLiftActive => OwnerGame.PlacingLargeBank;

    // Keyboard placement uses world coordinates. The camera follows the selected
    // column only when it would leave the visible gap between the HUD docks.
    internal void StartLiftColumn() => MoveLiftColumn(0, false);
    private void MoveLiftColumn(int offset, bool commit)
    {
        float center = (RailLeft + RailRight) * .5f;
        int width = OwnerGame.PlacementWidth(OwnerGame.ActiveTool);
        int current = _hovering && IsWorldPoint(_hover) ? Cell(_hover).X
            : Cell(new Vector2(center, Size.Y * .5f)).X - width / 2;
        int x = Math.Clamp(current + offset, 0, Math.Max(0, OwnerGame.World.SiteWidth - width));
        float left = CellCenter(x, 0).X;
        float min = RailLeft + Bay * Zoom;
        float max = RailRight - width * Bay * Zoom;
        if (min >= max || left < min || left > max)
            Pan(new Vector2(center - left - Math.Min((width - 1) * Bay * Zoom * .5f, (RailRight - RailLeft) * .3f), 0));
        _hover = new Vector2(CellCenter(x, 0).X, Size.Y * .5f);
        _hovering = true;
        QueueRedraw();
        if (commit) OwnerGame.CommitTransportDraft(OwnerGame.LiftColumn(x));
    }

    private TransportDraft? _dragSeed;
    private bool _editTop;
    public bool HasTransportDraft => _dragSeed != null;
    internal void FinishTransportPlacement()
    {
        // Keep the tool armed, but show the new installation until the pointer moves.
        _hovering = false;
        QueueRedraw();
    }

    public void CancelTransportDraft()
    {
        if (_dragSeed == null) return;
        _dragSeed = null;
        QueueRedraw();
    }

    public TransportDraft TransportDraftAt(int x, int floor)
    {
        if (_dragSeed is { } seed)
        {
            if (HighLiftActive && seed.MinFloor == floor) return OwnerGame.LiftColumn(seed.X);
            if (seed.Tool == "extend-elevator") return seed with {
                MinFloor = _editTop ? seed.MinFloor : floor, MaxFloor = _editTop ? floor : seed.MaxFloor };
            return seed with { MinFloor = Math.Min(seed.MinFloor, floor), MaxFloor = Math.Max(seed.MinFloor, floor) };
        }
        var tool = OwnerGame.ActiveTool;
        if (HighLiftActive) return OwnerGame.LiftColumn(x);
        if (Main.IsElevatorBuildTool(tool))
        {
            // Quote the next possible landing in either direction. A tall entrance
            // may contain pass-through levels, while an ordinary slab gap blocks the shaft.
            int NextLanding(int direction)
            {
                var target = floor + direction;
                while (OwnerGame.Session.Transport.CrossesLobbyVoid(x, target, Main.DraftFamily(tool), OwnerGame.PlacementWidth(tool)))
                    target += direction;
                return target;
            }
            var up = new TransportDraft(tool, x, floor, NextLanding(1));
            if (OwnerGame.PreviewTransportDraft(up).Success) return up;
            var down = new TransportDraft(tool, x, NextLanding(-1), floor);
            return OwnerGame.PreviewTransportDraft(down).Success || floor > 0 && !OwnerGame.World.HasFloor(up.MaxFloor, x)
                ? down : up;
        }
        if (tool == "extend-elevator" && OwnerGame.ElevatorAt(x, floor)?.Definition is { } bank
            && (floor == bank.MinFloor || floor == bank.MaxFloor))
            return new(tool, bank.X, bank.MinFloor, bank.MaxFloor, bank.Id);
        int height = Main.IsConnectionTool(tool)
            ? OwnerGame.Session.Transport.StairRunHeight(floor, x, Main.ConnectionDirection(tool)) : 0;
        return new(tool, x, floor, floor + height);
    }

    private void BeginTransportDraft(Vector2 point)
    {
        if (_dragSeed != null || !IsWorldPoint(point)) return;
        var cell = Cell(point);
        if (OwnerGame.ActiveTool == "extend-elevator")
        {
            var bank = OwnerGame.ElevatorAt(cell.X, cell.Floor)?.Definition;
            if (bank == null || cell.Floor != bank.MinFloor && cell.Floor != bank.MaxFloor)
            { OwnerGame.SetStatus("Choose the top or bottom handle of an existing elevator."); return; }
            _editTop = cell.Floor == bank.MaxFloor;
            _dragSeed = new("extend-elevator", bank.X, bank.MinFloor, bank.MaxFloor, bank.Id);
        }
        else
        {
            // A drag may replace an invalid configured range with a valid one.
            if (!HighLiftActive)
            {
                var check = OwnerGame.PreviewTransportDraft(TransportDraftAt(cell.X, cell.Floor));
                if (!check.Success) { OwnerGame.SetStatus(check.Message); return; }
            }
            _dragSeed = new(OwnerGame.ActiveTool, cell.X, cell.Floor, cell.Floor);
        }
        QueueRedraw();
    }

    public override void _Input(InputEvent @event)
    {
        if (OwnerGame.BlocksWorldInput) { CancelFloorDrag(); CancelTransportDraft(); return; }
        if (HighLiftActive && _dragSeed == null &&
            GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit) &&
            @event is InputEventKey { Pressed: true, CtrlPressed: false, MetaPressed: false, AltPressed: false } key &&
            key.Keycode is Key.Left or Key.Right or Key.Enter or Key.KpEnter)
        {
            bool confirm = key.Keycode is Key.Enter or Key.KpEnter;
            if (!confirm || !key.Echo) MoveLiftColumn(key.Keycode == Key.Left ? -1 : key.Keycode == Key.Right ? 1 : 0, confirm);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (HandleFloorInput(@event)) return;
        if (_dragSeed == null) return;
        if (DistrictInput.Cancel(@event)
            || @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
        {
            OwnerGame.SetTool("select");
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } released) return;
        var local = GetGlobalTransformWithCanvas().AffineInverse() * released.Position;
        var inside = IsWorldPoint(local);
        _hover = local; _hovering = inside;
        var cell = Cell(local); var draft = TransportDraftAt(cell.X, cell.Floor);
        CancelTransportDraft();
        if (inside) OwnerGame.CommitTransportDraft(draft);
        else OwnerGame.SetStatus("Placement cancelled outside the cutaway. Nothing was changed.");
        GetViewport().SetInputAsHandled();
    }

    // Both drawing passes consume the same quote. Release always obtains a fresh one.
    private (TransportDraft Draft, CommandResult Check) _drawQuote;
    internal TransportDraft? VisibleTransportDraft => _hovering && Main.IsTransportTool(OwnerGame.ActiveTool)
        ? _drawQuote.Draft : null;
    private (TransportDraft Draft, CommandResult Check) CurrentDraft()
    {
        var cell = Cell(_hover); var draft = TransportDraftAt(cell.X, cell.Floor);
        if (_dragSeed != null && !IsWorldPoint(_hover)) return (draft, new(false, "Release outside the cutaway to cancel."));
        return (draft, OwnerGame.PreviewTransportDraft(draft));
    }

    private bool DrawTransportFeedback()
    {
        if (!Main.IsTransportTool(OwnerGame.ActiveTool)) return false;
        var (draft, check) = _drawQuote;
        var warning = check.Success ? OwnerGame.TransportPlacementWarning(draft) : "";
        var panel = ConstructionHintArea(76);
        if (_hover.Y >= panel.Position.Y - Story * Zoom) panel.Position = new(panel.Position.X, 12);
        var anchoring = IsShaftAnchor(draft);
        var color = C(anchoring ? "83ccff" : check.Success ? "89edbd" : "ff9e92");
        var action = anchoring ? "DRAG" : !check.Success ? "BLOCKED" : draft.Tool switch {
            "inspect-transport" => "INSPECT", "remove-transport" => "REMOVE", _ => "READY" };
        var title = $"Bay {draft.X + 1}     {Main.FloorName(draft.MinFloor)}";
        if (draft.MinFloor != draft.MaxFloor) title += $" to {Main.FloorName(draft.MaxFloor)}";
        if (Main.IsConnectionTool(draft.Tool)) title += $"     {OwnerGame.PlacementWidth(draft.Tool)} × {draft.MaxFloor - draft.MinFloor}";
        if (draft.BankId != 0) title += $"     Elevator #{draft.BankId}";
        var hint = check.Message;
        if (check.Success && Main.IsElevatorBuildTool(draft.Tool))
        {
            var bank = OwnerGame.DraftBank(draft);
            title += $"     {bank.Stops.Length} stops";
            if (HighCapacityLift.Find(draft.Tool) is { } high)
            {
                int shafts = 1 + (bank.AdditionalShafts?.Length ?? 0);
                int cars = shafts * bank.CarsPerShaft;
                title += $"     {shafts * high.Width} bays";
                hint = $"{cars} {(cars == 1 ? "car" : "cars")}  ·  {cars * high.Capacity} seats  ·  {cars * high.Power} kW  ·  " +
                    $"{Main.Money(cars * high.DailyUpkeepMinor)}/day  ·  " +
                    (HasTransportDraft ? "Release to build" : HighLiftActive ? "Click or Enter" : "Drag to build");
            }
            else hint = "Solid squares are stops. Hollow squares are available landings.";
            hint += $"  ·  Auto machinery on {Main.FloorName(draft.MaxFloor + 1)}";
        }
        else if (check.Success && draft.Tool == "extend-elevator")
            hint = HasTransportDraft ? "Existing stops stay enabled. New landings start disabled." : "Drag this handle up or down.";
        else if (check.Success && Main.IsConnectionTool(draft.Tool) && draft.MaxFloor - draft.MinFloor > 1)
            hint = draft.Tool == "stair" ? "Click to build the full lobby staircase. Price includes every flight."
                : "Click to build both lanes through the lobby. Left goes up, right goes down.";
        else if (check.Success && draft.Tool == "escalator")
            hint = "Both directions included. Keep one bay clear beside other transport.";
        else if (check.Success && Main.IsConnectionTool(draft.Tool))
            hint = OwnerGame.Session.Rules.Transport.PlacementFor(Main.DraftFamily(draft.Tool)).MinimumTransitGapBays > 0
                ? "Click the lower landing. Shaded side bays show transport spacing." : "Click the lower landing.";
        if (OwnerGame.HudPlacement(title, check, warning.Length > 0 ? $"Warning · {warning}" : hint)) return true;
        DrawRect(panel, C("0c1b2f")); DrawRect(panel, C("426283"), false, 1);
        DrawRect(new Rect2(panel.Position, new Vector2(4, panel.Size.Y)), color);
        var label = panel.Position + new Vector2(17, 28);
        DrawString(Main.HeadingFont, label, action, HorizontalAlignment.Left, 110, 26, color);
        Caption(label + new Vector2(120, -2), title, 16, C("e9f4ff"), panel.Size.X - 313);
        if (check.CostMinor > 0)
            DrawString(Main.HeadingFont, panel.Position + new Vector2(panel.Size.X - 175, 28),
                Main.ExactMoney(check.CostMinor), HorizontalAlignment.Right, 156, 27, color);
        Caption(label + new Vector2(0, 27), warning.Length > 0 ? warning : hint, 15,
            C(warning.Length > 0 ? "ffcb78" : check.Success || anchoring ? "bbd1e8" : "ffb5a5"), panel.Size.X - 32);
        return true;
    }

    private bool IsShaftAnchor(TransportDraft draft) => HasTransportDraft && Main.IsElevatorBuildTool(draft.Tool)
        && draft.MinFloor == draft.MaxFloor && IsWorldPoint(_hover);

    private bool DrawTransportDraft()
    {
        if (!Main.IsTransportTool(OwnerGame.ActiveTool)) return false;
        _drawQuote = CurrentDraft();
        var (draft, check) = _drawQuote;
        var color = C(IsShaftAnchor(draft) ? "83ccff" : check.Success ? "a5e8cd" : "efa68c");
        StairDefinition? existing = null;
        if (draft.Tool is "inspect-transport" or "remove-transport")
        {
            existing = OwnerGame.ConnectionAt(draft.X, draft.MinFloor);
            if (existing is { } stair)
                draft = draft with { X = stair.X, MinFloor = stair.LowerFloor, MaxFloor = stair.LowerFloor + 1,
                    Tool = stair.Direction == 0 ? "stair" : "escalator" };
            else if (OwnerGame.ElevatorOrMachineryAt(draft.X, draft.MinFloor) is { } bank)
                draft = draft with { X = bank.Definition.X, MinFloor = bank.Definition.MinFloor, MaxFloor = bank.Definition.MaxFloor,
                    Tool = bank.Definition.ServiceOnly ? "elevator-service" : "elevator", BankId = bank.Definition.Id };
        }
        var selectedBank = draft.BankId == 0 ? null : OwnerGame.Session.Transport.Banks.FirstOrDefault(bank => bank.Definition.Id == draft.BankId)?.Definition;
        if (Main.IsElevatorBuildTool(draft.Tool) || draft.Tool == "extend-elevator" && selectedBank != null)
        {
            var definition = selectedBank ?? OwnerGame.DraftBank(draft);
            int bays = OwnerGame.Session.Transport.LaneWidth(definition);
            void ShowDrive(int x)
            {
                if (draft.BankId == 0 || draft.Tool == "extend-elevator")
                    DrawMachineRoom(definition.TypeId, x, draft.MaxFloor + 1, bays, 0, new Color(color, .75f));
                DrawRect(new Rect2(x * Bay, -(draft.MaxFloor + 2) * Story, bays * Bay, Story), color, false, 1);
            }
            ShowDrive(definition.X);
            if (definition.AdditionalShafts != null)
                foreach (var x in definition.AdditionalShafts.Select(s => s.X).Distinct())
                    if (x != definition.X) ShowDrive(x);
        }
        if (draft.Tool != "extend-elevator" && HighCapacityLift.Find(selectedBank?.TypeId ?? draft.Tool) is { } large)
        {
            DrawLargeBankDraft(draft, selectedBank ?? OwnerGame.DraftBank(draft), large, color);
            return true;
        }
        var family = selectedBank == null ? Main.DraftFamily(draft.Tool) : selectedBank.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
        var geometry = OwnerGame.Session.Rules.Transport.PlacementFor(family);
        var width = (selectedBank != null ? ExtentWidth(selectedBank)
            : existing == null ? geometry.WidthBays : OwnerGame.Session.Transport.ConnectionWidth(existing)) * Bay;
        var area = new Rect2(draft.X * Bay, -(draft.MaxFloor + 1) * Story, width, Math.Max(1, draft.MaxFloor - draft.MinFloor + 1) * Story);
        var footprints = existing == null ? OwnerGame.TransportDraftFootprints(draft) : OwnerGame.Session.Transport.FootprintsFor(existing);
        var stops = selectedBank?.Stops ?? (Main.IsElevatorBuildTool(draft.Tool) && footprints.Count > 0
            ? OwnerGame.DraftBank(draft).Stops : null);
        var cars = HighCapacityLift.IsLarge(selectedBank?.TypeId)
            ? OwnerGame.Session.Transport.Cars.Where(c => c.BankId == draft.BankId).ToLookup(c => c.X) : null;
        if (footprints.Count == 0) { DrawRect(area, new Color(color, .18f)); DrawRect(area, color, false, 2); }
        foreach (var footprint in footprints.Where(part => part.Channel != PlacementChannel.StructuralSupport))
        {
            var bounds = new Rect2(footprint.X * Bay, -(footprint.Floor + footprint.Height) * Story,
                footprint.Width * Bay, footprint.Height * Story);
            if (footprint.Channel == PlacementChannel.TransportInstallation)
            {
                // Parallel large shafts share the clearance around the outside of the bank.
                var span = cars == null ? bounds : area;
                if (footprint.MinimumTransitGapBays > 0 && bounds.Position.X == span.Position.X
                    && OwnerGame.ActiveTool is not ("inspect-transport" or "remove-transport"))
                {
                    var gap = footprint.MinimumTransitGapBays * Bay;
                    foreach (float side in new[] { span.Position.X - gap, span.End.X })
                    {
                        float left = Math.Max(0, side), right = Math.Min(OwnerGame.World.SiteWidth * Bay, side + gap);
                        if (right <= left) continue;
                        var margin = new Rect2(left, -(footprint.Floor + footprint.ClearanceHeight) * Story,
                            right - left, footprint.ClearanceHeight * Story);
                        DrawRect(margin, new Color(C("102035"), .45f));
                        DrawRect(margin, new Color(color, .6f), false, 1);
                        for (var y = Math.Max(margin.Position.Y, -Origin.Y / Zoom); y < Math.Min(margin.End.Y - 6, (Size.Y - Origin.Y) / Zoom); y += 14)
                            DrawLine(new(left + 3, y + 6), new(right - 3, y), new Color(color, .55f), 1.5f);
                    }
                }
                DrawRect(bounds, new Color(color, .18f)); DrawRect(bounds, color, false, 2);
            }
            else
            {
                DrawRect(bounds, new Color(color, .55f), false, 1);
                for (var floor = footprint.Floor; floor < footprint.Floor + footprint.Height; floor++)
                {
                    DrawLine(new Vector2(bounds.Position.X, -floor * Story - 5), new Vector2(bounds.End.X, -floor * Story - 5), color, 2);
                    if (stops != null)
                    {
                        var marker = new Rect2(bounds.GetCenter().X - 5, -(floor + .5f) * Story - 5, 10, 10);
                        DrawRect(marker.Grow(3), C("0d1b2e"));
                        bool served = cars == null ? stops.Contains(floor)
                            : cars[footprint.X + geometry.HorizontalClearanceBays].Any(c => c.RunningStops.Contains(floor));
                        DrawRect(marker, color, served, served ? -1 : 2);
                    }
                }
            }
        }
        if (Main.IsConnectionTool(draft.Tool))
        {
            DrawConnectionPath(draft.X, draft.MinFloor, width, draft.MaxFloor - draft.MinFloor, Main.ConnectionDirection(draft.Tool), color);
            var offset = area.End.X + 6 + Bay * Math.Max(geometry.HorizontalClearanceBays, geometry.MinimumTransitGapBays);
            DraftTag(new(offset, -draft.MinFloor * Story - 5), $"LOWER  {Main.FloorName(draft.MinFloor)}", color);
            DraftTag(new(offset, -draft.MaxFloor * Story - 5), $"UPPER  {Main.FloorName(draft.MaxFloor)}", color);
        }
        else if (draft.Tool == "extend-elevator" && HasTransportDraft)
        {
            var floor = _editTop ? draft.MaxFloor : draft.MinFloor;
            var offset = area.End.X + 6 + Bay * Math.Max(geometry.HorizontalClearanceBays, geometry.MinimumTransitGapBays);
            DraftTag(new(offset, -(floor + .5f) * Story + 11), $"#{draft.BankId} {(_editTop ? "TOP" : "BOTTOM")}  {Main.FloorName(floor)}", color);
        }
        return true;
    }

    private void DrawLargeBankDraft(TransportDraft draft, BankDefinition definition, HighCapacityLift spec, Color color)
    {
        float left = draft.X * Bay, top = -(draft.MaxFloor + 1) * Story;
        int lanes = 1 + (definition.AdditionalShafts?.Length ?? 0);
        float laneWidth = spec.Width * Bay;
        float height = (draft.MaxFloor - draft.MinFloor + 1) * Story;
        var width = lanes * laneWidth;
        if (HighLiftActive)
        {
            foreach (var x in new[] { left - Bay, left + width })
                if (x >= 0 && x < OwnerGame.World.SiteWidth * Bay)
                    DrawRect(new Rect2(x, top, Bay, height), new Color(color, .09f));
        }
        for (int i = 0; i < lanes; i++)
        {
            float x = left + i * laneWidth;
            var bounds = new Rect2(x, top, laneWidth, height);
            DrawRect(bounds, new Color(color, .21f));
            DrawRect(bounds, color, false, 2);
            foreach (int floor in definition.Stops)
            {
                if (floor < draft.MinFloor || floor > draft.MaxFloor) continue;
                float y = -floor * Story;
                DrawLine(new Vector2(x, y - 5), new Vector2(x + laneWidth, y - 5), color, 2);
                var marker = new Rect2(x + laneWidth * .5f - 5, y - Story * .5f - 5, 10, 10);
                DrawRect(marker.Grow(3), C("0d1b2e"));
                DrawRect(marker, color);
            }
        }
    }

    private void DraftTag(Vector2 position, string label, Color color)
    {
        float width = OwnerGame.Theme.DefaultFont.GetStringSize(label, fontSize: 13).X + 16;
        var point = Origin + position * Zoom;
        if (point.X + width > (_propertySidebar?.Position.X ?? Size.X)) point.X -= width + (Bay * 4 + 12) * Zoom;
        DrawSetTransform(Vector2.Zero);
        var box = new Rect2(point.X, point.Y - 22, width, 22);
        DrawRect(box, C("0d1b2e")); DrawRect(new Rect2(box.Position, new Vector2(3, 22)), color);
        Caption(box.Position + new Vector2(9, 16), label, 13, color);
        DrawSetTransform(Origin, 0, new(Zoom, Zoom));
    }

    private int ExtentWidth(BankDefinition bank) => HighCapacityLift.Find(bank.TypeId) is { } large
        ? large.Width * (1 + (bank.AdditionalShafts?.Length ?? 0)) : OwnerGame.Session.Transport.LaneWidth(bank);

    private void DrawElevatorHandles()
    {
        if (HasTransportDraft) return;
        foreach (var bank in OwnerGame.Session.Transport.Banks)
        foreach (var floor in new[] { bank.Definition.MinFloor, bank.Definition.MaxFloor })
        {
            int width = ExtentWidth(bank.Definition);
            var center = new Vector2((bank.Definition.X + width * .5f) * Bay, -(floor + .5f) * Story);
            var ink = C("ffcd77");
            var handle = new Rect2(center - new Vector2(11, 11), new Vector2(22, 22));
            DrawRect(handle, C("14223a")); DrawRect(handle, ink, false, 2);
            for (int i = -1; i <= 1; i++) DrawLine(center + new Vector2(-5, i * 4), center + new Vector2(5, i * 4), ink, 2);
            DraftTag(center + new Vector2(16, 11), $"#{bank.Definition.Id} {(floor == bank.Definition.MinFloor ? "BOTTOM" : "TOP")}", ink);
        }
    }

    private void DrawConnectionPath(int x, int lower, int width, int floors, int direction, Color color)
    {
        if (width == StairWidth || direction != 0)
        {
            var flight = new FlightArt(x, lower, floors, direction, width);
            var tint = new Color(color, .88f);
            DrawFlightLayer(flight, 0, tint);
            DrawFlightLayer(flight, 1, tint);
            return;
        }
        var opening = StairOpening(x, lower, width);
        var start = StairPosition(opening, lower, 0);
        var end = StairPosition(opening, lower, 1);
        DrawLine(start - new Vector2(3, 0), start + new Vector2(5, 0), color, 3);
        DrawLine(end - new Vector2(5, 0), end + new Vector2(3, 0), color, 3);
        const int count = 20;
        Vector2 At(float t) => StairPosition(opening, lower, t);
        for (var step = 0; step < count; step++)
        {
            var a = At((float)step / count); var b = At((float)(step + 1) / count);
            DrawLine(a, new Vector2(b.X, a.Y), color, 2);
            DrawLine(new Vector2(b.X, a.Y), b, color, 1);
        }
    }
}
