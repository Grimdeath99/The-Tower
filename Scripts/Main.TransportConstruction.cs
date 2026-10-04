using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public sealed record TransportDraft(string Tool, int X, int MinFloor, int MaxFloor, int BankId = 0);

public partial class Main
{
    public (int Floor, int X)? SelectedConnection { get; private set; }
    private OptionButton _transportToolChoice = null!;
    private static readonly (string Tool, string Label)[] ConstructionTools = [
        ("stair", "Stairs"), ("escalator-up", "Escalator · up"), ("escalator-down", "Escalator · down"),
        ("elevator", "Local elevator"), ("elevator-express", "Express elevator"), ("elevator-service", "Service elevator"),
        ("extend-elevator", "Edit shaft extent"), ("inspect-transport", "Inspect transport"),
        ("inspect-room", "Inspect room"), ("remove-transport", "Remove transport") ];

    private void BuildTransportToolPalette(VBoxContainer library)
    {
        library.AddChild(Text("TRANSPORT CONSTRUCTION", 11, Muted));
        _transportToolChoice = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var choice in ConstructionTools) _transportToolChoice.AddItem(choice.Label);
        library.AddChild(_transportToolChoice);
        library.AddChild(Button("Use transport tool", () => SetTool(ConstructionTools[_transportToolChoice.Selected].Tool),
            "Choose a complete connection or drag an elevator in the cutaway. Transport tools select transport over rooms."));
    }

    public static bool IsTransportTool(string tool) => ConstructionTools.Any(choice => choice.Tool == tool) && tool != "inspect-room";
    public static bool IsElevatorBuildTool(string tool) => tool is "elevator" or "elevator-express" or "elevator-service";
    public static bool IsConnectionTool(string tool) => tool is "stair" or "escalator-up" or "escalator-down";
    public static TransportFamily DraftFamily(string tool) => tool == "stair" ? TransportFamily.Stair
        : tool.StartsWith("escalator", StringComparison.Ordinal) ? TransportFamily.Escalator
        : tool == "elevator-service" ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
    public int PlacementWidth(string tool) => Session.Transport.Ruleset.PlacementFor(DraftFamily(tool)).WidthBays;

    public StairDefinition? ConnectionAt(int x, int floor) => Session.Transport.Stairs
        .Where(connection => x >= connection.X && x < connection.X + PlacementWidth(connection.Direction == 0 ? "stair" : "escalator-up")
            && (connection.LowerFloor == floor || connection.LowerFloor + 1 == floor))
        .OrderBy(connection => connection.LowerFloor == floor ? 0 : 1).FirstOrDefault();

    public BankView? ElevatorAt(int x, int floor) => Session.Transport.Banks.FirstOrDefault(bank =>
        floor >= bank.Definition.MinFloor && floor <= bank.Definition.MaxFloor
        && Session.Transport.Cars.Any(car => car.BankId == bank.Definition.Id && x >= car.X
            && x < car.X + PlacementWidth(bank.Definition.ServiceOnly ? "elevator-service" : "elevator")));

    private BankDefinition DraftBank(TransportDraft draft)
    {
        var profile = Session.Transport.Ruleset;
        var ids = Session.Transport.Banks.Select(bank => bank.Definition.Id).ToHashSet();
        var id = 1; while (ids.Contains(id)) id++;
        var all = Enumerable.Range(draft.MinFloor, Math.Max(1, draft.MaxFloor - draft.MinFloor + 1)).ToArray();
        var everyFloor = draft.Tool == "elevator-express" ? profile.ExpressStopsAtEveryFloor : profile.LocalStopsAtEveryFloor;
        return new(id, draft.X, draft.MinFloor, draft.MaxFloor, everyFloor ? all : [draft.MinFloor, draft.MaxFloor],
            profile.DefaultElevatorCapacity, profile.DefaultTravelTicksPerFloor, profile.DefaultDoorTicks,
            draft.Tool == "elevator-service", Landings: all,
            TypeId: draft.Tool == "elevator-service" ? "service" : draft.Tool == "elevator-express" ? "express" : "local");
    }

    public CommandResult PreviewTransportDraft(TransportDraft draft)
    {
        if (draft.X is < 0 or >= ConstructionWorld.Width) return new(false, "Outside the building's horizontal boundary.");
        if (draft.MinFloor < ConstructionWorld.MinFloor || draft.MaxFloor > ConstructionWorld.MaxFloor)
            return new(false, "A landing is outside the building's floor limits.");
        if (draft.Tool == "stair") return Session.Transport.ValidateStair(draft.MinFloor, draft.X, _rules.StairCostMinor);
        if (draft.Tool is "escalator-up" or "escalator-down")
            return Session.Transport.ValidateEscalator(draft.MinFloor, draft.X, draft.Tool == "escalator-up" ? 1 : -1, _rules.EscalatorCostMinor);
        if (IsElevatorBuildTool(draft.Tool)) return Session.Transport.ValidateInstallBank(DraftBank(draft), _rules.ElevatorCostMinor);
        if (draft.Tool == "extend-elevator") return draft.BankId == 0 ? new(false, "Press an existing elevator's top or bottom handle.")
            : Session.Transport.ValidateResizeBank(draft.BankId, draft.MinFloor, draft.MaxFloor, World.FloorCostMinor);
        if (draft.Tool == "remove-transport")
        {
            if (ConnectionAt(draft.X, draft.MinFloor) is { } connection)
                return Session.Transport.ValidateRemoveStair(connection.LowerFloor, connection.X);
            if (ElevatorAt(draft.X, draft.MinFloor) is { } bank) return Session.Transport.ValidateRemoveBank(bank.Definition.Id);
            return new(false, "No transport here. Rooms are not affected by this tool.");
        }
        return new(true, "Click transport to inspect it; select Inspect room for the room beneath it.");
    }

    public IReadOnlyList<PlacementFootprint> TransportDraftFootprints(TransportDraft draft)
    {
        if (draft.BankId != 0 && Session.Transport.GetResizeDefinition(draft.BankId, draft.MinFloor, draft.MaxFloor) is { } resized)
            return Session.Transport.FootprintsFor(resized);
        if (IsConnectionTool(draft.Tool)) return Session.Transport.FootprintsFor(new StairDefinition(draft.MinFloor, draft.X,
            draft.Tool == "stair" ? 0 : draft.Tool == "escalator-up" ? 1 : -1));
        if (IsElevatorBuildTool(draft.Tool) && draft.MinFloor >= ConstructionWorld.MinFloor
            && draft.MaxFloor <= ConstructionWorld.MaxFloor && draft.MinFloor < draft.MaxFloor)
            return Session.Transport.FootprintsFor(DraftBank(draft));
        return [];
    }

    public string TransportPlacementWarning(TransportDraft draft)
    {
        if (!IsConnectionTool(draft.Tool) && !IsElevatorBuildTool(draft.Tool)) return "";
        var entrance = World.Rooms.FirstOrDefault(room => room.DefinitionId == "lobby" && room.Floor == 0 && Session.OperationFor(room.Id)?.Open == true);
        if (entrance == null) return "Access warning: no open ground lobby. Construction is allowed.";
        var activity = draft.Tool == "elevator-service" ? TransportActivity.MaintenanceDuty : TransportActivity.Public;
        if (!Session.Transport.CanReach(entrance.Floor, entrance.X, draft.MinFloor, draft.X, activity)
            && !Session.Transport.CanReach(entrance.Floor, entrance.X, draft.MaxFloor, draft.X, activity))
            return "Access warning: neither landing currently connects to the entrance for this activity. Construction is allowed.";
        return "";
    }

    public void CommitTransportDraft(TransportDraft draft)
    {
        if (draft.Tool == "inspect-transport") { InspectTransportAt(draft.X, draft.MinFloor); return; }
        var valid = PreviewTransportDraft(draft);
        if (!valid.Success) { SetStatus("NOT CHANGED: " + valid.Message); return; }
        var warning = TransportPlacementWarning(draft);
        CommandResult result;
        if (draft.Tool == "stair") result = Session.Transport.BuildStair(draft.MinFloor, draft.X, _rules.StairCostMinor);
        else if (draft.Tool is "escalator-up" or "escalator-down") result = Session.Transport.BuildEscalator(draft.MinFloor, draft.X,
            draft.Tool == "escalator-up" ? 1 : -1, _rules.EscalatorCostMinor);
        else if (IsElevatorBuildTool(draft.Tool)) result = Session.Transport.InstallBank(DraftBank(draft), _rules.ElevatorCostMinor);
        else if (draft.Tool == "extend-elevator") result = Session.Transport.ResizeBank(draft.BankId, draft.MinFloor, draft.MaxFloor, World.FloorCostMinor);
        else if (ConnectionAt(draft.X, draft.MinFloor) is { } connection) result = Session.Transport.RemoveStair(connection.LowerFloor, connection.X);
        else if (ElevatorAt(draft.X, draft.MinFloor) is { } bank) result = Session.Transport.RemoveBank(bank.Definition.Id);
        else result = new(false, "The selected transport was removed before this action.");
        if (result.Success) PlayCue(660);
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
        var name = connection.Direction == 0 ? "STAIRS" : "ESCALATOR";
        _demolishSelection.Disabled = !Session.Transport.ValidateRemoveStair(connection.LowerFloor, connection.X).Success;
        _demolishSelection.Text = "Remove selected connection"; _manageSelection.Disabled = true; _locateSelection.Disabled = true;
        _inspector.Text = $"{name}\nLower landing {FloorName(connection.LowerFloor)} · bay {connection.X + 1}\nUpper landing {FloorName(connection.LowerFloor + 1)}\n"
            + (connection.Direction == 0 ? "Travel: both directions" : connection.Direction > 0 ? "Travel: up" : "Travel: down")
            + "\n\nOne complete floor-to-floor unit. Room ownership and capacity are separate. Use Inspect room to select the room beneath it.";
        return true;
    }
}
