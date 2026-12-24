using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public sealed record TransportDraft(string Tool, int X, int MinFloor, int MaxFloor, int BankId = 0);

public partial class Main
{
    private const string RoomTransportHint = "Elevator stops, stairs and escalators can share any floor of this room.";
    public (int Floor, int X)? SelectedConnection { get; private set; }
    private static readonly (string Tool, string Label)[] ConstructionTools = [
        ("stair", "Stairs · 3 bays"), ("escalator", "Escalator · 3 bays"),
        ("elevator", "Local elevator"), ("elevator-express", "Express elevator"), ("elevator-service", "Service elevator"),
        ("extend-elevator", "Edit shaft extent"), ("inspect-transport", "Inspect transport"),
        ("inspect-room", "Inspect room"), ("remove-transport", "Remove transport") ];

    private void BuildTransportToolPalette(VBoxContainer library)
    {
        foreach (var (tool, label) in ConstructionTools)
        {
            if (tool is "stair" or "elevator" or "extend-elevator")
                library.AddChild(Text(tool switch { "stair" => "CLICK LOWER LANDING", "elevator" => "DRAG VERTICALLY",
                    _ => "EDIT & INSPECT" }, 12, Muted));
            var hint = tool == "stair" ? $"Click the leftmost bay. Stairs span entrance and Sky Lobbies when the floor above is in place. {Money(_rules.StairCostMinor)} per floor."
                : IsConnectionTool(tool) ? $"Both directions in one installation. Click the lower left bay. Escalators fit entrance and Sky Lobbies once the floor above is built. {Money(_rules.EscalatorCostMinor)} per floor."
                : IsElevatorBuildTool(tool) ? "Drag vertically through rooms and Sky Lobbies. Open atrium levels have no stops. " + Money(_rules.ElevatorCostMinor) + " per installation."
                : tool == "extend-elevator" ? "Drag the top or bottom of a shaft to change its extent."
                : tool == "inspect-room" ? "Select the room behind transport." : "Target transport only. Rooms are preserved.";
            AddTool(library, tool, label, hint);
            var button = _toolButtons[tool];
            button.Name = tool;
            button.AddThemeFontSizeOverride("font_size", 14);
            button.CustomMinimumSize = new Vector2(0, 34);
            var symbol = tool switch { "stair" => "stairs", "escalator" => tool,
                "extend-elevator" => "edit", "inspect-transport" => "search", "inspect-room" => "office",
                "remove-transport" => "trash", _ => "lift" };
            button.Icon = HudIcon(symbol, 20, tool == "remove-transport" ? "ffae97" : IsConnectionTool(tool) ? "7ee1cb" : "83ccff");
        }
    }

    public static bool IsTransportTool(string tool) => ConstructionTools.Any(choice => choice.Tool == tool) && tool != "inspect-room";
    public static bool IsElevatorBuildTool(string tool) => tool is "elevator" or "elevator-express" or "elevator-service";
    public static int ConnectionDirection(string tool) => tool == "escalator" ? 1 : 0;
    private long FlightCost(string tool) => tool == "stair" ? _rules.StairCostMinor : _rules.EscalatorCostMinor;
    public static bool IsConnectionTool(string tool) => tool is "stair" or "escalator";
    public static TransportFamily DraftFamily(string tool) => tool == "stair" ? TransportFamily.Stair
        : tool == "escalator" ? TransportFamily.Escalator
        : tool == "elevator-service" ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
    public int PlacementWidth(string tool) => Session.Rules.Transport.PlacementFor(DraftFamily(tool)).WidthBays;

    public StairDefinition? ConnectionAt(int x, int floor) => Session.Transport.Stairs
        .Where(connection => x >= connection.X && x < connection.X + Session.Transport.ConnectionWidth(connection)
            && (connection.LowerFloor == floor || connection.LowerFloor + 1 == floor))
        .OrderBy(connection => connection.LowerFloor == floor ? 0 : 1).FirstOrDefault();

    public BankView? ElevatorAt(int x, int floor) => Session.Transport.Banks.FirstOrDefault(bank =>
        floor >= bank.Definition.MinFloor && floor <= bank.Definition.MaxFloor
        && Session.Transport.Cars.Any(car => car.BankId == bank.Definition.Id && x >= car.X
            && x < car.X + PlacementWidth(bank.Definition.ServiceOnly ? "elevator-service" : "elevator")));

    internal BankDefinition DraftBank(TransportDraft draft)
    {
        var profile = Session.Rules.Transport;
        var ids = Session.Transport.Banks.Select(bank => bank.Definition.Id).ToHashSet();
        var id = 1; while (ids.Contains(id)) id++;
        var all = Enumerable.Range(draft.MinFloor, Math.Max(1, draft.MaxFloor - draft.MinFloor + 1))
            .Where(floor => !Session.Transport.CrossesLobbyVoid(draft.X, floor, DraftFamily(draft.Tool))).ToArray();
        var everyFloor = draft.Tool == "elevator-express" ? profile.ExpressStopsAtEveryFloor : profile.LocalStopsAtEveryFloor;
        return new(id, draft.X, draft.MinFloor, draft.MaxFloor, everyFloor ? all : [draft.MinFloor, draft.MaxFloor],
            profile.DefaultElevatorCapacity, profile.DefaultTravelTicksPerFloor, profile.DefaultDoorTicks,
            draft.Tool == "elevator-service", Landings: all,
            TypeId: draft.Tool == "elevator-service" ? "service" : draft.Tool == "elevator-express" ? "express" : "local");
    }

    public CommandResult PreviewTransportDraft(TransportDraft draft)
    {
        if (!IsTransportTool(draft.Tool)) return new(false, "Select a transport tool first.");
        if (draft.X < 0 || draft.X >= World.SiteWidth) return new(false, "Outside the building's horizontal boundary.");
        if (draft.MinFloor < ConstructionWorld.MinFloor) return new(false, "Lower landing is outside the building.");
        if (draft.MaxFloor > ConstructionWorld.MaxFloor) return new(false, "Upper landing is outside the building.");
        if (IsConnectionTool(draft.Tool)) return Session.Transport.ValidateStairRun(draft.MinFloor, draft.X,
            draft.MaxFloor - draft.MinFloor, FlightCost(draft.Tool), ConnectionDirection(draft.Tool));
        if (IsElevatorBuildTool(draft.Tool)) return draft.MinFloor >= draft.MaxFloor
            ? new(false, "Drag up or down to another floor.", _rules.ElevatorCostMinor)
            : Session.Transport.ValidateInstallBank(DraftBank(draft), _rules.ElevatorCostMinor);
        if (draft.Tool == "extend-elevator") return draft.BankId == 0 ? new(false, "Press an existing elevator's top or bottom handle.")
            : Session.Transport.ValidateResizeBank(draft.BankId, draft.MinFloor, draft.MaxFloor, World.Catalog.FloorConstructionCostMinor);
        if (draft.Tool is "remove-transport" or "inspect-transport")
        {
            if (ConnectionAt(draft.X, draft.MinFloor) is { } connection)
            {
                var name = connection.Direction == 0 ? "Stairs" : "Two-way escalator";
                var target = $"{name} · {FloorName(connection.LowerFloor)} to {FloorName(connection.LowerFloor + 1)}";
                if (draft.Tool == "inspect-transport") return new(true, target);
                var check = Session.Transport.ValidateRemoveStair(connection.LowerFloor, connection.X);
                return check.Success ? new(true, "Remove " + target) : check;
            }
            if (ElevatorAt(draft.X, draft.MinFloor) is { } bank)
            {
                var d = bank.Definition;
                var target = $"Elevator #{d.Id} · {FloorName(d.MinFloor)} to {FloorName(d.MaxFloor)}";
                if (draft.Tool == "inspect-transport") return new(true, target);
                var check = Session.Transport.ValidateRemoveBank(d.Id);
                return check.Success ? new(true, "Remove " + target) : check;
            }
            return new(false, "No transport here. Rooms are not affected by this tool.");
        }
        return new(false, "Unknown transport action.");
    }

    public IReadOnlyList<PlacementFootprint> TransportDraftFootprints(TransportDraft draft)
    {
        if (draft.BankId != 0 && Session.Transport.GetResizeDefinition(draft.BankId, draft.MinFloor, draft.MaxFloor) is { } resized)
            return Session.Transport.FootprintsFor(resized);
        if (IsConnectionTool(draft.Tool))
        {
            var flight = Session.Transport.FootprintsFor(new StairDefinition(draft.MinFloor, draft.X,
                ConnectionDirection(draft.Tool)));
            int extra = draft.MaxFloor - draft.MinFloor - 1;
            if (extra is not (1 or 2)) return flight;
            return flight.Select(p => p with { Height = p.Height + extra, ClearanceHeight = p.ClearanceHeight + extra }).ToArray();
        }
        if (IsElevatorBuildTool(draft.Tool) && draft.MinFloor >= ConstructionWorld.MinFloor
            && draft.MaxFloor <= ConstructionWorld.MaxFloor && draft.MinFloor < draft.MaxFloor)
            return Session.Transport.FootprintsFor(DraftBank(draft));
        return [];
    }

    public string TransportPlacementWarning(TransportDraft draft)
    {
        if (!IsConnectionTool(draft.Tool) && !IsElevatorBuildTool(draft.Tool)) return "";
        var entrance = FloorEntrance(Session);
        if (entrance == null) return "Access warning: no open ground lobby. Construction is allowed.";
        var activity = draft.Tool == "elevator-service" ? TransportActivity.MaintenanceDuty : TransportActivity.Public;
        int[] boarding = IsConnectionTool(draft.Tool) ? [draft.MinFloor, draft.MaxFloor] : DraftBank(draft).Stops;
        if (!Session.Rules.Transport.Allows(activity, DraftFamily(draft.Tool)) ||
            !Session.Transport.CanAccessAny(entrance.Floor, entrance.X, draft.X, boarding, activity))
            return "Access warning: no boarding point is reachable from the lobby yet. You can still build.";
        return "";
    }

    public void CommitTransportDraft(TransportDraft draft)
    {
        if (draft.Tool != ActiveTool || BlocksWorldInput || IsPlanning) return;
        if (draft.Tool == "inspect-transport") { InspectTransportAt(draft.X, draft.MinFloor); return; }
        var valid = PreviewTransportDraft(draft);
        if (!valid.Success) { SetStatus("NOT CHANGED: " + valid.Message); return; }
        var warning = TransportPlacementWarning(draft);
        CommandResult result;
        if (IsConnectionTool(draft.Tool)) result = EditSession().Transport.BuildStairRun(draft.MinFloor, draft.X,
            draft.MaxFloor - draft.MinFloor, FlightCost(draft.Tool), ConnectionDirection(draft.Tool));
        else if (IsElevatorBuildTool(draft.Tool)) result = EditSession().Transport.InstallBank(DraftBank(draft), _rules.ElevatorCostMinor);
        else if (draft.Tool == "extend-elevator") result = EditSession().Transport.ResizeBank(draft.BankId, draft.MinFloor, draft.MaxFloor, World.Catalog.FloorConstructionCostMinor);
        else if (draft.Tool == "remove-transport" && ConnectionAt(draft.X, draft.MinFloor) is { } connection) result = EditSession().Transport.RemoveStair(connection.LowerFloor, connection.X);
        else if (draft.Tool == "remove-transport" && ElevatorAt(draft.X, draft.MinFloor) is { } bank) result = EditSession().Transport.RemoveBank(bank.Definition.Id);
        else result = new(false, "The selected transport was removed before this action.");
        if (result.Success) { Canvas.FinishTransportPlacement(); PlayCue(660); }
        Refresh(); SetStatus((result.Success ? "DONE: " : "NOT CHANGED: ") + result.Message + (warning.Length == 0 ? "" : " " + warning));
    }

    public bool InspectTransportAt(int x, int floor)
    {
        if (ConnectionAt(x, floor) is { } connection)
        {
            ClearEntitySelection(); SelectedConnection = (connection.LowerFloor, connection.X);
            SetTool("select"); Refresh(); return true;
        }
        if (ElevatorAt(x, floor) is { } bank) { SelectBank(bank.Definition.Id); return true; }
        SetStatus("No transport here. Choose Inspect room to select the tenant room."); return false;
    }

    private bool RefreshConnectionInspector()
    {
        if (SelectedConnection is not { } selected) return false;
        var connection = Session.Transport.Stairs.FirstOrDefault(stair => stair.LowerFloor == selected.Floor && stair.X == selected.X);
        if (connection == null) { SelectedConnection = null; return false; }
        int width = Session.Transport.ConnectionWidth(connection);
        var name = connection.Direction == 0 ? $"STAIRS  ·  {width} × 1" : $"ESCALATOR  ·  {width} × 1";
        string span = width == 1 ? $"bay {connection.X + 1}" : $"bays {connection.X + 1}–{connection.X + width}";
        var removal = Session.Transport.ValidateRemoveStair(connection.LowerFloor, connection.X);
        _demolishSelection.Disabled = !removal.Success;
        _demolishSelection.Text = "Remove selected connection"; _manageSelection.Disabled = true; _locateSelection.Disabled = true;
        _inspector.Text = $"{name}\nLower landing {FloorName(connection.LowerFloor)} · {span}\nUpper landing {FloorName(connection.LowerFloor + 1)}\n"
            + (connection.Direction != 0 && Canvas.UsesLobbyEscalator(connection.X, connection.LowerFloor, Session.Transport.ConnectionWidth(connection))
                ? "Left lane up · Right lane down" : "Travel: both directions")
            + (connection.PowerLost ? "\nNo power. New trips will use another route." : "")
            + (connection.LegacyNarrow ? "\n\nOriginal narrow flight. Rebuilding needs three bays." :
                connection.Direction == 0 ? "\n\nStack another flight at the same left bay to continue through a tall lobby." : "")
            + "\n\nUse Inspect room to select the room behind it."
            + (removal.Success ? "" : "\n\n" + removal.Message);
        return true;
    }
}
