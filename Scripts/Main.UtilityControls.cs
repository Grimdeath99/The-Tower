using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Button _utilityWarning = null!;
    internal string UtilityOverlay { get; private set; } = "All";

    internal static string UtilityColor(string state) => state switch
    {
        "Served" => Green,
        "Constrained" => Gold,
        "Disconnected" => "ff968c",
        _ => "c2cce2"
    };

    private static string UtilityTrace(UtilityInfo info) =>
        $"Zone {info.Zone}  ·  {info.Group}  ·  {info.State}" +
        (info.State == info.Status ? "" : "\n" + info.Status);

    private void RefreshUtilityWarning(RoomInstance? room)
    {
        _utilityWarning.Visible = false;
        if (room == null || _propertyTab != 0 || UtilityCatalog.IsRoom(room.DefinitionId)) return;
        var group = Overlay == "Utilities" ? UtilityOverlay : "All";
        if (Session.UtilityInfo(room.Id, group) is not { } meter ||
            meter.State == "Served" && Overlay != "Utilities") return;
        _utilityWarning.Text = UtilityTrace(meter);
        if (Overlay == "Utilities") _utilityWarning.Text += "\n" + meter.Flow;
        _utilityWarning.Icon = DistrictIcons.Utility(meter.Group, 20);
        if (_propertySignals.Visible && _propertySignals.Text.Contains(meter.Status))
        {
            _propertySignals.Text = string.Join("\n", _propertySignals.Text.Split('\n').Where(line => line != meter.Status));
            _propertySignals.Visible = _propertySignals.Text.Length > 0;
        }
        _utilityWarning.AddThemeColorOverride("font_color", new Color(UtilityColor(meter.State)));
        DistrictHints.Set(_utilityWarning, meter.Flow + "\nInspect this service zone in Analytics.");
        _utilityWarning.Visible = true;
    }

    private void TraceSelectedUtility()
    {
        if (SelectedId is not long id) return;
        string group = Overlay == "Utilities" ? UtilityOverlay : "All";
        if (Session.UtilityInfo(id, group) is { } meter) OpenUtilityReport(meter.Group, id);
    }

    private void OpenUtilityControls(long id)
    {
        if (AnalyticsOpen) CloseAnalytics();
        if (!Managing) ShowSidebarHome(true);
        if (_managePage != "Health" || _manageMode != "Health") VisitManagePage("Health");
        _roomDetailSelection = id;
        _roomDetailTab = "Network";
        ManageWorldRoom(id);
        _manageDetailScroll.ScrollVertical = 0;
    }

    private void UtilityMetrics(UtilityDefinition device, UtilityInfo meter, RoomOperation op)
    {
        int load = (int)Math.Round(meter.Utilization * 100);
        SetPropertyMetric(0, "On duty", device.Staff == 0 ? "Automated" : WithCapacity(op.Staff, device.Staff));
        SetPropertyMetric(1, "Daily costs", ExactMoney(meter.DailyMinor));
        _propertyMetrics[2].Icon.Texture = HudIcon("bolt", 24, Gold);
        SetPropertyMetric(2, "Load", $"{load}%", load);
        _propertyMetrics[3].Icon.Texture = HudIcon("wrench", 24);
        SetPropertyMetric(3, "Condition", $"{op.Condition}%", op.Condition);
        _propertyMetrics[4].Icon.Texture = HudIcon("status", 24, UtilityColor(meter.State));
        SetPropertyMetric(4, $"Zone {meter.Zone}", meter.State, color: new Color(UtilityColor(meter.State)));
        DistrictHints.Set(_propertyMetrics[4].Value, meter.Status + "\n" + meter.Details);
        _propertySignals.Text = string.Join("\n", new[] { meter.Status, meter.Flow, meter.Reserve, meter.Details }
            .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
        _propertySignals.Visible = true;
    }

    private void UtilityConsumerCard(VBoxContainer body, long id)
    {
        string group = Overlay == "Utilities" ? UtilityOverlay : "All";
        if (Session.UtilityInfo(id, group) is not { } meter)
        {
            RoomFact(body, "Utilities", Session.HasUtilities(id) ? "Supplied" : "No free slot", "bolt");
            return;
        }
        RoomFact(body, $"Zone {meter.Zone}  ·  {meter.Group}", meter.State, "bolt");
        body.AddChild(Wrap(meter.Status, 15, new Color(UtilityColor(meter.State))));
        RoomNote(body, meter.Flow);
        if (!string.IsNullOrWhiteSpace(meter.Details)) RoomNote(body, meter.Details);
        body.AddChild(ManageButton("utility-trace", "Trace service", () => OpenUtilityReport(meter.Group, id)));
    }

    private void UtilityControls(VBoxContainer body, RoomInstance room, UtilityDefinition device, RoomOperation op, bool network)
    {
        long id = room.Id;
        if (Session.UtilityInfo(id) is not { } meter)
        {
            RoomNote(body, "Waiting for a utility reading.");
            return;
        }
        device = UtilityDisplayInfo(device);
        var panel = Column(4);
        if (device.Id == WorkshopId) RoomNote(panel, device.Role);
        panel.AddChild(Wrap(UtilityTrace(meter), 16, new Color(UtilityColor(meter.State))));
        panel.AddChild(Wrap(meter.Flow, 15, Ink));
        if (!string.IsNullOrWhiteSpace(meter.Reserve)) panel.AddChild(Wrap(meter.Reserve, 15, Accent));
        int load = (int)Math.Round(meter.Utilization * 100);
        RoomFact(panel, "Load", load + "%", "bolt", load);
        RoomFact(panel, "Condition", op.Condition + "%", "wrench", op.Condition);
        RoomFact(panel, "Staff", device.Staff == 0 ? "Automated" : WithCapacity(op.Staff,device.Staff), "people");
        RoomFact(panel, "Daily costs", ExactMoney(meter.DailyMinor), "dollar");
        RoomNote(panel, $"{device.Capacity}  ·  {device.Draw} kW peak");
        if (!string.IsNullOrWhiteSpace(meter.Details)) RoomNote(panel, meter.Details);
        var job = Session.OpenServiceTasksFor(id).OrderBy(t => t.CreatedTick).FirstOrDefault();
        if (job != null) RoomNote(panel, ServiceTaskLine(job));
        body.AddChild(Surface(panel, "102b40", 11, 8));

        void Change(CommandResult result)
        {
            ApplyOperation(result);
            RefreshManage();
        }
        body.AddChild(Heading("Supply priority", 22));
        var priorities = Row(4);
        string[] levels = ["Low", "Normal", "High"];
        for (int i = 0; i < levels.Length; i++)
        {
            int level = i;
            var button = ManageButton("utility-priority-" + level, levels[level],
                () => Change(EditSession().SetUtilityPriority(id, level)), selected: meter.Priority == level);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            priorities.AddChild(button);
        }
        body.AddChild(priorities);
        var actions = new GridContainer { Columns = 2 };
        void ActionButton(string key, string label, Action action)
        {
            var button = ManageButton("utility-" + key, label, action);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            actions.AddChild(button);
        }
        ActionButton("switch", op.Open ? "Shut down" : "Reopen", () => Change(EditSession().SetOpen(id, !op.Open)));
        ActionButton("repair", "Request repair", () => Change(EditSession().RequestUtilityRepair(id)));
        if (device.Staff > 0) ActionButton("staff", "Set staffing", () => OpenRoomEdit(id, RoomEdit.Staff));
        if (device.Id is "standby-generator" or "spare-parts-store")
            ActionButton("delivery", device.Id == "standby-generator" ? "Order fuel" : "Order kits",
                () => Change(EditSession().RequestUtilityDelivery(id)));
        ActionButton("move", "Relocate", () => BeginUtilityMove(room));
        ActionButton("report", "View network", () => OpenUtilityReport(device.Group, id));
        body.AddChild(actions);
        if (network)
        {
            body.AddChild(Heading("Connections", 22));
            RoomNote(body, device.Connections);
            var local = World.Rooms.Where(r => r.Id != id && UtilityCatalog.Find(r.DefinitionId)?.Group == device.Group)
                .Select(r => (Room: r, Meter: Session.UtilityInfo(r.Id)))
                .Where(r => r.Meter?.Zone == meter.Zone).OrderBy(r => r.Room.Floor).ToArray();
            if (local.Length == 0) RoomNote(body, $"No other {device.Group.ToLowerInvariant()} equipment in this zone.");
            foreach (var link in local)
            {
                var name = UtilityDisplay(Catalog.Get(link.Room.DefinitionId)).Name;
                var button = ManageButton("linked-unit-" + link.Room.Id,
                    $"{FloorName(link.Room.Floor)}   ·   {name}   ·   {link.Meter!.State}",
                    () => { OpenUtilityControls(link.Room.Id); LocateManagedRoom(link.Room.Id); });
                button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                body.AddChild(button);
            }
        }
    }
}
