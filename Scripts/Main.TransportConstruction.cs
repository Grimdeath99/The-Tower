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
        ("elevator", "Local elevator"), ("elevator-deluxe", "Deluxe quiet local"),
        ("elevator-express", "Express elevator"), ("elevator-service", "Maintenance / freight"),
        (HighCapacityLift.LargeId, HighCapacityLift.Large.Name),
        (HighCapacityLift.ExpressLargeId, HighCapacityLift.ExpressLarge.Name),
        ("stair", "Stairs · 3 bays"), ("escalator", "Escalator · 3 bays"),
        ("extend-elevator", "Edit shaft extent"), ("inspect-transport", "Inspect transport"),
        ("inspect-room", "Inspect room"), ("remove-transport", "Remove transport") ];

    private void BuildTransportToolPalette(VBoxContainer library)
    {
        foreach (var (tool, label) in ConstructionTools)
        {
            if (tool is "stair" or "elevator" or "extend-elevator")
                library.AddChild(Text(tool switch { "stair" => "CLICK LOWER LANDING", "elevator" => "ELEVATORS  ·  DRAG",
                    _ => "EDIT & INSPECT" }, 12, Muted));
            var large = HighCapacityLift.Find(tool);
            var hint = large != null
                ? $"{large.Width} × 1 bays  ·  {large.Capacity} seats  ·  Rank 3. Drag to build. Starts with {(large.Express ? "both endpoints" : "all usable floors")} enabled. Stops on request."
                : tool == "stair" ? $"Click the leftmost bay. Stairs span entrance and Sky Lobbies when the floor above is in place. {Money(_rules.StairCostMinor)} per floor."
                : IsConnectionTool(tool) ? $"Both directions in one installation. Click the lower left bay. Escalators fit entrance and Sky Lobbies once the floor above is built. {Money(_rules.EscalatorCostMinor)} per floor."
                : IsElevatorBuildTool(tool) ? $"{_rules.Transport.SeatsFor(StandardModel(tool))} seats per car  ·  {Money(_rules.ElevatorCostMinor)} per installation. " +
                    (tool == "elevator-service" ? "Staff and service crews only. Provide a public route for tenants and visitors." :
                        "Drag vertically through rooms and Sky Lobbies. Open atrium levels have no stops.")
                : tool == "extend-elevator" ? "Drag the top or bottom of a shaft to change its extent."
                : tool == "inspect-room" ? "Select the room behind transport." : "Target transport only. Rooms are preserved.";
            AddTool(library, tool, label, hint);
            var button = _toolButtons[tool];
            button.Name = tool;
            button.FocusMode = FocusModeEnum.All;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            button.AddThemeFontSizeOverride("font_size", 14);
            button.CustomMinimumSize = new Vector2(0, 34);
            var symbol = tool switch { "stair" => "stairs", "escalator" => tool,
                "extend-elevator" => "edit", "inspect-transport" => "search", "inspect-room" => "office",
                "remove-transport" => "trash", _ => "lift" };
            button.Icon = HudIcon(symbol, 20, tool == "remove-transport" ? "ffae97" : IsConnectionTool(tool) ? "7ee1cb"
                : large == null ? "83ccff" : large.Express ? "ffbd64" : "59e4dc");
            if (tool == HighCapacityLift.ExpressLargeId) AddBankOptions(library);
        }
    }

    private void AddBankOptions(VBoxContainer library)
    {
        _liftPickerButton = Button("Bank options  ·  F9", OpenLiftPicker,
            "Choose up to four shafts and eight cars per shaft, a floor range and additional express stops.");
        _liftPickerButton.Name = "BankOptions";
        _liftPickerButton.FocusMode = FocusModeEnum.All;
        _liftPickerButton.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _liftPickerButton.Icon = HudIcon("layers", 20, "9cdfff");
        _liftPickerButton.AddThemeStyleboxOverride("normal", Box("173d60", "4e95c6"));
        library.AddChild(_liftPickerButton);
    }

    public static bool IsTransportTool(string tool) => ConstructionTools.Any(choice => choice.Tool == tool) && tool != "inspect-room";
    public static bool IsElevatorBuildTool(string tool) => HighCapacityLift.IsLarge(tool) || tool is "elevator" or "elevator-deluxe" or "elevator-express" or "elevator-service";
    private static string StandardModel(string tool) => tool switch
    {
        "elevator-deluxe" => "deluxe", "elevator-express" => "express", "elevator-service" => "freight", _ => "local"
    };
    public static int ConnectionDirection(string tool) => tool == "escalator" ? 1 : 0;
    private long FlightCost(string tool) => tool == "stair" ? _rules.StairCostMinor : _rules.EscalatorCostMinor;
    public static bool IsConnectionTool(string tool) => tool is "stair" or "escalator";
    public static TransportFamily DraftFamily(string tool) => tool == "stair" ? TransportFamily.Stair
        : tool == "escalator" ? TransportFamily.Escalator
        : tool == "elevator-service" ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
    public int PlacementWidth(string tool) => HighCapacityLift.Find(tool) is { } spec
        ? spec.Width * (_liftPlan?.Lanes ?? 1) : Session.Rules.Transport.PlacementFor(DraftFamily(tool)).WidthBays;

    public StairDefinition? ConnectionAt(int x, int floor) => Session.Transport.ConnectionAt(x, floor);
    public BankView? ElevatorAt(int x, int floor) => Session.Transport.BankAt(x, floor);

    public BankView? ElevatorOrMachineryAt(int x, int floor) =>
        ElevatorAt(x, floor) ?? Session.Transport.MachineryAt(x, floor);

    internal BankDefinition DraftBank(TransportDraft draft)
    {
        var profile = Session.Rules.Transport;
        var ids = Session.Transport.Banks.Select(bank => bank.Definition.Id).ToHashSet();
        var id = 1; while (ids.Contains(id)) id++;
        if (HighCapacityLift.Find(draft.Tool) is { } spec)
            return Session.Transport.PrepareLargeBank(spec.Definition(id, draft.X, draft.MinFloor, draft.MaxFloor,
                _liftPlan?.Lanes ?? 1, _liftPlan?.Intermediate ?? [], carsPerShaft: _liftPlan?.CarsPerShaft ?? 1));
        var all = Enumerable.Range(draft.MinFloor, Math.Max(1, draft.MaxFloor - draft.MinFloor + 1))
            .Where(floor => !Session.Transport.CrossesLobbyVoid(draft.X, floor, DraftFamily(draft.Tool))).ToArray();
        var everyFloor = draft.Tool == "elevator-express" ? profile.ExpressStopsAtEveryFloor : profile.LocalStopsAtEveryFloor;
        string model = StandardModel(draft.Tool);
        return new(id, draft.X, draft.MinFloor, draft.MaxFloor, everyFloor ? all : [draft.MinFloor, draft.MaxFloor],
            profile.SeatsFor(model), profile.DefaultTravelTicksPerFloor, profile.DefaultDoorTicks,
            draft.Tool == "elevator-service", Landings: all, TypeId: model);
    }

    public CommandResult PreviewTransportDraft(TransportDraft draft)
    {
        if (!IsTransportTool(draft.Tool)) return new(false, "Select a transport tool first.");
        if (draft.X < 0 || draft.X >= World.SiteWidth) return new(false, "Outside the building's horizontal boundary.");
        if (draft.MinFloor < ConstructionWorld.MinFloor) return new(false, "Lower landing is outside the building.");
        if (draft.MaxFloor > ConstructionWorld.MaxFloor) return new(false, "Upper landing is outside the building.");
        if (HighCapacityLift.IsLarge(draft.Tool)) return PreviewLiftColumn(draft);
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
            if (ElevatorOrMachineryAt(draft.X, draft.MinFloor) is { } bank)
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
        if (draft.BankId != 0 && draft.Tool != "extend-elevator" &&
            Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == draft.BankId) is { } existing)
            return Session.Transport.FootprintsFor(existing.Definition);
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
        else if (HighCapacityLift.IsLarge(draft.Tool)) result = EditSession().BuildLargeBank(DraftBank(draft));
        else if (IsElevatorBuildTool(draft.Tool)) result = EditSession().Transport.InstallBank(DraftBank(draft), _rules.ElevatorCostMinor);
        else if (draft.Tool == "extend-elevator") result = EditSession().Transport.ResizeBank(draft.BankId, draft.MinFloor, draft.MaxFloor, World.Catalog.FloorConstructionCostMinor);
        else if (draft.Tool == "remove-transport" && ConnectionAt(draft.X, draft.MinFloor) is { } connection) result = EditSession().Transport.RemoveStair(connection.LowerFloor, connection.X);
        else if (draft.Tool == "remove-transport" && ElevatorOrMachineryAt(draft.X, draft.MinFloor) is { } bank) result = EditSession().Transport.RemoveBank(bank.Definition.Id);
        else result = new(false, "The selected transport was removed before this action.");
        if (result.Success)
        {
            Canvas.FinishTransportPlacement();
            if (PlacingLargeBank) SetTool("select");
            PlayCue(660);
        }
        Refresh(); SetStatus((result.Success ? "DONE: " : "NOT CHANGED: ") + result.Message + (warning.Length == 0 ? "" : " " + warning));
    }

    private int InstalledCarAt(BankDefinition bank, int x)
    {
        int width = Session.Transport.LaneWidth(bank);
        var fleet = Session.Transport.Cars.Where(c => c.BankId == bank.Id);
        // An empty shaft uses its original front handle for a targeted refit.
        return fleet.Where(c => x >= c.X && x < c.X + width).MinBy(c => c.Slot)?.CarId
            ?? Session.Transport.PhysicalShafts(bank).First(s => x >= s.X && x < s.X + width).Id;
    }

    internal void ManageCar(CarView car) => OpenLiftManagement(car.BankId, car.CarId);

    private void StartTransportTool(string tool, int? bankId, int? shaftX = null)
    {
        SetTool(tool);
        if (bankId is not int id || Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == id) is not { } bank) return;
        // Extent handles belong to shafts, even when every car has been removed.
        var d = bank.Definition;
        int floor = tool == "extend-elevator" ? d.MaxFloor : d.MinFloor;
        Canvas.Pan(new Vector2(Canvas.Size.X * .5f, Canvas.Size.Y * .5f) - Canvas.CellCenter(shaftX ?? d.X, floor));
    }

    internal bool ManageElevatorAt(int x, int floor)
    {
        if (ElevatorOrMachineryAt(x, floor) is not { } bank || !ShowShaft(bank.Definition.Id)) return false;
        OpenLiftManagement(bank.Definition.Id, InstalledCarAt(bank.Definition, x));
        return true;
    }

    public bool InspectTransportAt(int x, int floor)
    {
        if (ConnectionAt(x, floor) is { } connection)
        {
            ClearEntitySelection(); SelectedConnection = (connection.LowerFloor, connection.X);
            SetTool("select"); Refresh(); return true;
        }
        if (ElevatorOrMachineryAt(x, floor) is { } bank)
        {
            var definition = bank.Definition;
            int carId = InstalledCarAt(definition, x);
            if (Session.Transport.Cars.Any(c => c.BankId == definition.Id && c.CarId == carId)) SelectBank(definition.Id, carId);
            else OpenLiftManagement(definition.Id, carId);
            return true;
        }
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
        _demolishSelection.Text = connection.Direction == 0 ? "Remove stairs" : "Remove escalator"; _manageSelection.Disabled = true; _locateSelection.Disabled = true;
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
