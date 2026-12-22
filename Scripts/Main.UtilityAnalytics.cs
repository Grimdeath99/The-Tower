using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private long? _utilityReportRoom;

    private void OpenUtilityReport(string group = "All", long? target = null)
    {
        _scope = new();
        _investigating = null;
        _returnScope = null;
        _analyticsFinanceRoom = null;
        _analyticsTab = "Utilities";
        _transactionPage = _roomPage = 0;
        _utilityReportRoom = target;
        UtilityOverlay = UtilitySystems.Contains(group) ? group : "All";
        if (target.HasValue) SelectView("Utilities");
        OpenAnalytics();
    }

    private void TraceService(long room, string group)
    {
        CloseAnalytics();
        if (UtilitySystems.Contains(group)) UtilityOverlay = group;
        SelectView("Utilities");
        LocateRoom(room);
        if (Session.UtilityInfo(room, UtilityOverlay) is { } info)
            SetStatus($"Zone {info.Zone}  ·  {info.Group}  ·  {info.Status}");
    }

    private void UtilitySupplyControls()
    {
        var tray = Column(4);
        tray.AddChild(Heading("Supply switches", 22));
        var switches = Row(5);
        foreach (var (system, online) in new[] { ("Grid", Session.GridOnline), ("Fibre", Session.WiredOnline), ("Servers", Session.AppsOnline) })
        {
            string action = online ? "Isolate " : "Restore ";
            var button = AnalyticsAction("supply-" + system, action + system.ToLowerInvariant(), () =>
            {
                var result = EditSession().SetUtilitySupply(system, !online);
                ApplyOperation(result);
                RenderAnalytics();
                Canvas.QueueRedraw();
            }, "Switch supply for the whole tower. Backup is limited by connected capacity.", !online);
            button.Disabled = IsPlanning;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            switches.AddChild(button);
        }
        tray.AddChild(switches);
        tray.AddChild(Wrap("Changes affect the entire tower. Isolate a supply to check your backup under load.", 14, Muted));
        _analyticsBody.AddChild(Surface(tray, "0e2238", 10, 7));
    }

    private void UtilityReadings()
    {
        var controls = Row(7);
        controls.AddChild(Heading("Service map", 23));
        controls.AddChild(AnalyticsPicker("utility-system", UtilitySystems, Array.IndexOf(UtilitySystems, UtilityOverlay), i =>
        {
            _preferredUtilityOverlay = UtilityOverlay = UtilitySystems[i];
            SaveUtilityFilters();
            _roomPage = 0;
            SelectView("Utilities");
            RenderAnalytics();
        }, "Choose a system to show in the tower and report."));
        controls.AddChild(AnalyticsAction("utility-build", "Build", () =>
        {
            CloseAnalytics();
            ShowBuildCategory("Utilities", UtilityOverlay.ToLowerInvariant());
        }));
        _analyticsBody.AddChild(controls);
        var entries = _report.Conditions.Rooms.Select(r => (Room: r, Info: Session.UtilityInfo(r.RoomId, UtilityOverlay)))
            .Where(entry => UtilityOverlay == "All" || entry.Info?.Group == UtilityOverlay)
            .OrderByDescending(entry => entry.Room.RoomId == _utilityReportRoom)
            .ThenBy(entry => entry.Info?.State switch
            {
                "Disconnected" => 0, "Offline" => 1, "Constrained" => 2, "Served" => 3,
                _ => entry.Room.Supplied ? 3 : 2
            }).ThenByDescending(entry => entry.Room.Task != null)
            .ThenByDescending(entry => entry.Room.Noise).ThenBy(entry => entry.Room.RoomId).ToArray();
        var legend = Row(8);
        foreach (var state in new[] { "Served", "Constrained", "Disconnected", "Offline" })
        {
            int count = entries.Count(entry => (entry.Info?.State ?? (entry.Room.Supplied ? "Served" : "Constrained")) == state);
            var cell = Wrap($"{state}  {count}", 14, new Color(UtilityColor(state)));
            cell.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            cell.SizeFlagsStretchRatio = state == "Disconnected" ? 1.4f : state == "Constrained" ? 1.25f : .9f;
            legend.AddChild(cell);
        }
        _analyticsBody.AddChild(legend);
        Note("Choose Trace to locate a room and highlight its service zone.");
        int skip = Pages("Room services", entries.Length, false);
        foreach (var (room, meter) in entries.Skip(skip).Take(10))
        {
            var stack = Column(4);
            var detail = meter == null ? room.Supplied ? "Supplied" : "Unserved" : UtilityTrace(meter);
            if (room.Noise.HasValue) detail += $"   ·   Noise {room.Noise}/24";
            if (room.Task is { } task) detail += $"\n{task.Kind} · {task.Status}   {task.Reason}";
            AddRoomLine(stack, room.RoomId, detail, "utility");
            if (meter != null)
            {
                var line = Row(6);
                var summary = Wrap(string.Join("\n", new[] {meter.Flow, meter.Reserve, meter.Details}
                    .Where(s => !string.IsNullOrWhiteSpace(s))), 14, new Color(UtilityColor(meter.State)));
                summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                line.AddChild(summary);
                line.AddChild(AnalyticsAction("trace-" + room.RoomId, "Trace",
                    () => TraceService(room.RoomId, meter.Group)));
                stack.AddChild(line);
                if (meter.Suggestion is { } id && UtilityCatalog.Find(id) is { } suggestion)
                    stack.AddChild(AnalyticsAction("suggestion-" + room.RoomId, "View " + suggestion.Name, () =>
                    {
                        CloseAnalytics();
                        FocusBuildEntry("Utilities", id);
                    }));
            }
            if (room.NoiseSourceId is long source)
                stack.AddChild(AnalyticsAction("source-" + room.RoomId, "Locate noise source  ·  #" + source,
                    () => { CloseAnalytics(); LocateRoom(source); }));
            _analyticsBody.AddChild(Surface(stack, "0e2238", 10, 6));
        }
    }
}
