using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyAnalytics()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Analytics: " + message);
        }
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Click(string key)
        {
            var control = _analyticsControls[key];
            if (_analyticsBody.IsAncestorOf(control)) _analyticsScroll.EnsureControlVisible(control);
            await Layout();
            var point = control.GetGlobalRect().GetCenter();
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
            await Layout();
        }
        void Pick(string key, int index) =>
            _analyticsControls[key].EmitSignal(OptionButton.SignalName.ItemSelected,index);
        void KeyPress(Key key)
        {
            foreach (bool down in new[] { true,false })
                GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = down }, true);
        }
        void Fits()
        {
            Check(_analyticsPanel.GetGlobalRect().End.X <= GetViewportRect().End.X + 1 &&
                _analyticsBody.GetCombinedMinimumSize().X <= _analyticsScroll.Size.X + 1, $"{_analyticsTab} is wider than its viewport. Panel ends at {_analyticsPanel.GetGlobalRect().End}, viewport {GetViewportRect()}, header {_topBar.GetCombinedMinimumSize()}, footer {_bottomBar.GetCombinedMinimumSize()}, body {_analyticsBody.GetCombinedMinimumSize()}");
            foreach (string tab in AnalyticsTabs)
                Check(_analyticsPanel.GetGlobalRect().Encloses(_analyticsControls["tab-" + tab].GetGlobalRect()), "Clipped tab " + tab);
        }
        // The default 64 by 64 headless window produces a tall, square layout with no overflow.
        if (DisplayServer.GetName() == "headless") GetWindow().Size = new Vector2I(1672,940);
        _runner.SetSpeed(0);
        await Layout();
        Session.Advance(OS.GetCmdlineUserArgs().Contains("--management-captures") ? 8100 : 510);
        Refresh();
        SelectView("Traffic");
        var saved = Session.Serialize();
        var point = Canvas.CellCenter(3,3);
        SetTool("floor");
        OpenAnalytics();
        await Layout();
        Check(_floorReport?.Tick == Session.Tick && _floorReport.Totals.Ratings == _report.Conditions.Rooms.Length &&
            _floorError == null, "Missing committed floor totals. " + _floorError);
        Check(ActiveTool == "select" && Overlay == "Traffic" && _analyticsTab == "Overview", "Opening disturbed toolbar state.");
        Fits();
        await CaptureManagementView("analytics-overview");
        await Click("cards");
        await Click("choose-noise");
        Check(!_analyticsControls.ContainsKey("metric-noise"), "Hidden card still present.");
        await Click("choose-noise"); await Click("cards");
        Check(_analyticsControls.ContainsKey("metric-noise"), "Card could not be restored.");
        await Click("metric-lift");
        Check(_analyticsTab == "Traffic" && _scope.Days == 0, "Card navigation failed.");
        var chart = (AnalyticsChart)_analyticsControls["chart"];
        chart.GrabFocus();
        KeyPress(Key.End);
        int last = chart.CursorIndex;
        KeyPress(Key.Left);
        Check(last > 0 && chart.CursorIndex == last-1 && chart._GetTooltip(new Vector2(30,40)).Length > 0, "Chart navigation or tooltip missing.");
        await CaptureManagementView("analytics-traffic");
        await Click("tab-Utilities");
        Check(Overlay == "Traffic","Tab changed live overlay.");
        await Click("show");
        Check(Overlay == "Utilities" && _views["Utilities"].ButtonPressed, "Toolbar not synchronized.");
        await CaptureManagementView("analytics-utilities");
        await Click("tab-Satisfaction"); await Click("show");
        await CaptureManagementView("analytics-satisfaction");
        await Click("tab-Finance"); await Click("expand");
        Check(_analyticsExpanded && _analyticsPanel.Size.X > 900, "Expand failed.");
        Fits();
        await CaptureManagementView("analytics-finance");
        await Click("expand"); await Click("tab-Overview");
        Pick("period",2); Pick("floor",1); Pick("model",1);
        Check(_scope.Days == 7 && _scope.Model != null && _scope.Floor == World.Floors.Max(), "Scope lost its period.");
        await Layout(); await Click("metric-dollar");
        Check(_analyticsTab == "Finance" && _scope.Days == 7 && _scope.Model != null, "Card discarded scope.");
        await Click("tab-Overview");
        Pick("period",0); Pick("floor",0); Pick("model",0); Pick("sort",3);
        await Layout(); await Click("all-floors");
        Check(World.Floors.All(f => _analyticsControls.ContainsKey("row-" + f)), "All floors omitted a level.");
        Pick("sort",0); await Layout();
        await Click("row--3");
        Check(((Label)_analyticsControls["floor-summary"]).Text.Contains("Gross"), "Floor detail omitted its report.");
        Check(_expandedFloor == -3 && _analyticsScroll.ScrollVertical > 0,  $"Basement expansion or scrolling failed. Selected {_expandedFloor}, scroll {_analyticsScroll.ScrollVertical}, bounds {_analyticsControls["row--3"].GetGlobalRect()}");
        Pick("sort",2); await Layout();
        Check(_expandedFloor == -3 && _analyticsControls.ContainsKey("locate-floor"),"Sort lost selection.");
        Check(point == Canvas.CellCenter(3,3), "Auto-panned before Locate.");
        await Click("locate-floor");
        Check(point != Canvas.CellCenter(3,3), "Floor locate did not move camera.");
        var room = World.Rooms.First(r => r.Floor == -3);
        await Click("inspect-level-" + room.Id);
        Check(!AnalyticsOpen && SelectedId == room.Id, "Room inspection failed.");
        ResetAnalytics(); Canvas.ResetView();
        var originalSizing = _previewSizing;
        PreviewSizing(new(100,130));
        OpenAnalytics(); await Layout();
        Fits();
        await CaptureManagementView("analytics-large");
        var window = GetWindow();
        var originalSize = window.Size;
        foreach (var size in new Vector2I[] { new(960,540),new(1280,720),new(1920,1080),new(2560,1080) })
        {
            window.Size = size;
            await Layout(); RenderAnalytics(0); await Layout();
            Fits();
            GD.Print($"ANALYTICS_LAYOUT: requested {size}, window {window.Size}, canvas {GetViewportRect().Size}");
            if (size.X == 960) await CaptureManagementView("analytics-compact");
        }
        window.Size = originalSize; await Layout();
        foreach (string tab in AnalyticsTabs)
        {
            SwitchAnalytics(tab); await Layout(); Fits();
        }
        PreviewSizing(new(75,100));
        SwitchAnalytics("Overview"); await Layout(); Fits();
        KeyPress(Key.Escape); await Layout();
        Check(!AnalyticsOpen && _analyticsProperty.Visible, "Escape did not restore inspector.");
        PreviewSizing(originalSizing);
        Check(Session.Serialize() == saved,"Read-only UI changed paused gameplay.");
        Session.Transport.SetBankOutOfService(1,true);
        Session.Advance(120); Refresh();
        OpenAlerts(); await Layout();
        var alert = VisibleIssues().First(a => a.Id == "bank:1");
        Check(_alerts.Text.StartsWith(VisibleIssues().Length + " ") &&
            _analyticsControls.Keys.Count(key => key.StartsWith("investigate-")) == VisibleIssues().Length,"Active badge mismatch.");
        Pick("alert-severity",1); Pick("alert-topic",1); await Layout();
        Check(VisibleIssues().All(a => a.Severity == "Critical" && a.Tab == "Traffic") &&
            _analyticsControls.Keys.Count(key => key.StartsWith("investigate-")) == VisibleIssues().Length, "Filtered badge mismatch.");
        await CaptureManagementView("analytics-alerts");
        await Click("investigate-" + alert.Id);
        Check(_analyticsTab == "Traffic" && _scope.Floor == alert.Floor && _investigating == alert.Id,"Investigation scope incorrect.");
        await Click("tab-Overview");
        Check(_scope.Floor == null && _alertSeverity == 1 && _alertTopic == 1, "Return lost context.");
        await Click("locate-alert-bank:1");
        Check(!AnalyticsOpen && SelectedBankId == 1, "Bank location failed.");
        OpenAnalytics(); await Layout(); await Click("close");
        Check(!AnalyticsOpen, "Close button failed.");
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Session.BuildLobby(0,8,14,1);
        for (int level = 1; level <= 249; level++) Session.BuildFloorSpan(level,8,14);
        for (int level = -1; level >= -10; level--) Session.BuildFloorSpan(level,8,14);
        ResetSessionView();
        OpenAnalytics(); await Layout();
        await Click("all-floors");
        Check(Enumerable.Range(-10,260).All(f => _analyticsControls.ContainsKey("row-" + f)),"Tall tower omitted a level.");
        await Click("row--10");
        Check(AnalyticsLevel == -10 && _analyticsScroll.ScrollVertical > 6000, "B10 was not reachable through the list.");
        CloseAnalytics();
        GD.Print("ANALYTICS_SMOKE_PASS: dock, charts, focus, period, severity, rows, alerts, overlays, navigation and pause.");
    }
}
