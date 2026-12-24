using Godot;
using VerticalDistrict.Core;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    // All bounds here are in post-fit menu units. The cutaway and its pointer
    // coordinates belong to TowerCanvas, independently of these controls.
    private readonly List<Control> _hudSecondary = [];
    private Button _hudStats = null!, _hudInspector = null!;
    private Button? _hudFullscreen;
    private Control _hudViews = null!;
    private OptionButton _hudViewPicker = null!;
    private ScrollContainer _finderResults = null!;
    private VBoxContainer _hudFinance = null!, _hudPeople = null!, _hudRating = null!;
    private AcceptDialog? _hudDetails;
    private Label _hudReading = null!;
    private bool _compactFigures, _tightFigures, _drawerMode, _showDrawer;
    private (long?, long?, int?, (int,int)?) _drawerSelection;

    private void FitHudText()
    {
        if (_topBar == null || _bottomBar == null) return;
        bool enlarged = _interfaceTextSize > 16;
        _brandTitle.Text = enlarged ? "VERTICAL DISTRICT" : "V E R T I C A L   D I S T R I C T";
        _speedDetails.Visible = !enlarged;
        RefreshPrestigeHud();
    }

    private void FitAdaptiveHud()
    {
        if (_bottomBar == null || _uiStage == null || UiSize.X < 1) return;
        var width = UiSize.X;
        var enlarged = UiTextFactor > 1.1f;
        _drawerMode = width < (enlarged ? 1280 : 1150);
        bool shortBar = width < 1550 * UiTextFactor;
        _bottomBar.AddThemeConstantOverride("separation", shortBar ? 5 : 13);
        _speedDetails.Visible = !shortBar && _interfaceTextSize <= 18;
        _hudViewPicker.Visible = shortBar;
        _hudViewPicker.CustomMinimumSize = new(width < 980 ? 142 : 188, 46);
        _hudViews.Visible = !shortBar;
        if (_hudFullscreen != null) _hudFullscreen.Visible = width >= 980;
        _roomFinder.CustomMinimumSize = new(shortBar ? 132 : 242, 48);
        _roomFinder.PlaceholderText = shortBar ? "Find…" : "Search rooms, tenants…";
        FitFinderResults();
        FitPropertyText();
        bool wasCompact = _compactFigures;
        FitHudFigures();
        if (Session != null && (_initialized || _calendar.Text.Length > 0) && (wasCompact || _compactFigures))
            RefreshOperationsHud();

        if (_hudPreview == null)
        {
            _hudPreview = Wrap("", 14);
            _hudPreview.Name = "PlacementFeedback";
            _hudHint = Surface(_hudPreview, "102338", 10, 5);
            _hudHint.Visible = false;
            _uiFloating.AddChild(_hudHint);
            _uiFloating.MoveChild(_hudHint, 1);
            _toolLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            foreach (var panel in new[] { _hudHint, _toolPanel, _statusPanel })
                panel.MouseFilter = MouseFilterEnum.Ignore;
        }
        if (!Managing)
        {
            _uiSidebar.Visible = !AnalyticsOpen || width >= 1250;
            _uiSidebar.OffsetTop = UiSize.Y < 650 ? 4 : 15;
            var railWidth = enlarged ? Math.Max(270, MathF.Ceiling(192 * UiTextFactor)) : 218;
            _uiSidebar.CustomMinimumSize = new(railWidth, 0);
            _uiSidebar.OffsetRight = railWidth;
            _uiProperty.OffsetLeft = -(enlarged ? 430 : 420);
            _uiProperty.OffsetRight = -10;
            _uiProperty.OffsetTop = UiSize.Y < 650 ? 5 : 25;
            _uiProperty.OffsetBottom = UiSize.Y < 650 ? -5 : -50;
        }
        RefreshPlacementHud();
    }

    private void FitFinderResults()
    {
        if (_finderResults == null) return;
        _finderResults.CustomMinimumSize = new(0, Math.Clamp(_matches.GetCombinedMinimumSize().Y, 42,
            Math.Max(42, UiSize.Y - 235)));
    }

    private bool NeedCompactFigures => UiSize.X < 1590 * UiTextFactor ||
        _funds.Text.Length > 16 || _operatingValue.Text.Length > 34;

    private void FitHudFigures()
    {
        _compactFigures = NeedCompactFigures;
        _tightFigures = UiSize.X < 1020 * UiTextFactor;
        _topBar.AddThemeConstantOverride("separation", _tightFigures ? 6 : _compactFigures ? 12 : 14);
        foreach (var child in _hudSecondary) child.Visible = !_compactFigures;
        if (!_tightFigures)
        {
            _hudRating.Show();
            _hudPeople.Show();
            _weather.Show();
        }
        _funds.HorizontalAlignment = _operatingValue.HorizontalAlignment = _compactFigures
            ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _hudStats.Visible = _tightFigures;
        _alerts.CustomMinimumSize = new(_tightFigures ? 64 : 158, 39);
        _hudFinance.SizeFlagsHorizontal = _compactFigures ? SizeFlags.ExpandFill : SizeFlags.Fill;
        // Keep a useful minimum width while containers move between layouts.
        // A temporary one-pixel column would wrap a whole balance digit by digit.
        _hudFinance.CustomMinimumSize = new(_compactFigures ? 178 * UiTextFactor : 0, 0);
        _funds.AutowrapMode = _compactFigures && _funds.Text.Length > 16
            ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _operatingValue.AutowrapMode = _compactFigures && _operatingValue.Text.Length > 34
            ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _prestigeHud.Icon = HudIcon("district", _compactFigures ? 30 : 43, "86c6ff");
        _prestigeHud.IconAlignment = _compactFigures ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        if (!_compactFigures)
        {
            _prestigeHud.Text = "";
            _prestigeHud.AccessibilityName = "Tower prestige";
        }
    }

    private void UpdateHudFigures(DateTime date, int alerts)
    {
        if (_compactFigures != NeedCompactFigures ||
            (_funds.AutowrapMode != TextServer.AutowrapMode.Off) != (_funds.Text.Length > 16) ||
            (_operatingValue.AutowrapMode != TextServer.AutowrapMode.Off) != (_operatingValue.Text.Length > 34))
            FitHudFigures();
        if (_compactFigures)
        {
            _prestigeHud.Text = _tightFigures ? $"R{Session.EarnedRank}" : $"Rank {Session.EarnedRank}";
            _prestigeHud.AccessibilityName = $"Prestige rank {Session.EarnedRank} · {Session.PermitLevels} levels";
            _calendar.Text = $"Y{(Session.Day - 1) / 365 + 1}  {date.ToString("MMM d", CultureInfo.InvariantCulture)}";
            _clockLabel.Text = date.AddHours(Session.Hour).AddMinutes(Session.Minute).ToString("ddd HH:mm", CultureInfo.InvariantCulture);
            if (_tightFigures && Session.Billing.LastSettledDay == Session.Day-1)
                _operatingValue.Text = "Net " + (Session.TodayProfitMinor >= 0 ? "+" : "") + FinanceMoney(Session.TodayProfitMinor);
            if (_tightFigures) _alerts.Text = alerts.ToString(CultureInfo.InvariantCulture);
        }
        _alerts.AccessibilityName = $"{alerts} active alerts";
        if (_hudDetails?.Visible == true) RefreshHudStats();
    }

    private void OpenHudStats()
    {
        if (_hudDetails == null)
        {
            _hudDetails = Dialog("District details", new(540, 410), out var body);
            _hudDetails.Name = "DistrictDetailsPanel";
            body.AddChild(_hudReading = Wrap("", 17, Ink));
            _hudDetails.VisibilityChanged += () =>
            {
                if (!_hudDetails.Visible && _hudStats.IsVisibleInTree()) _hudStats.GrabFocus();
            };
        }
        RefreshHudStats();
        _hudDetails.PopupCentered();
        _hudDetails.GetOkButton().GrabFocus();
    }

    private void RefreshHudStats()
    {
        _hudReading.Text = $"{DistrictDate(Session.Day)}  ·  {_clockLabel.Text}\n" +
            $"Cash   {_funds.Text}\nOperating today   {FinanceMoney(Session.TodayProfitMinor)}\n\n" +
            $"Inside / registered   {_populationValue.Text}\nTower rating   {_satisfactionValue.Text} / 5\n" +
            $"Active alerts   {Session.AnalyticsAlerts.Count}\n\n" +
            $"Prestige   {Session.EarnedRank} · {Catalog.GetRank(Session.EarnedRank).Name}\n" +
            $"Building permit   {Session.PermitLevels} levels including G";
    }

    private void ToggleHudInspector()
    {
        _showDrawer = !_showDrawer;
        RefreshPlacementHud();
    }

    private Label _hudPreview = null!;
    private Control _hudHint = null!;
    private string? _previewTool;
    private bool UsesHudFeedback => _drawerMode || UiTextFactor != 1 || UiScale != 1;

    private void RefreshPlacementHud()
    {
        if (_hudHint == null) return;
        bool placing = ActiveTool != "select";
        var selection = (SelectedId, SelectedPersonId, SelectedBankId, SelectedConnection);
        if (selection != _drawerSelection)
        {
            _drawerSelection = selection;
            _showDrawer = selection != default;
        }
        _hudInspector.Visible = _drawerMode && !Managing && !AnalyticsOpen && !placing;
        if (_previewTool != ActiveTool || !UsesHudFeedback) ClearHudPlacement();
        if (Managing || AnalyticsOpen) return;

        _uiProperty.Visible = !_drawerMode || (_showDrawer && !placing);
        _hudInspector.SetPressedNoSignal(_uiProperty.Visible);

        // Reserve only the gap between the two docks. Build cards and search
        // results can scroll independently of this fixed quote and warning.
        var left = _uiSidebar.OffsetRight + 8;
        var right = UiSize.X + (_uiProperty.Visible ? _uiProperty.OffsetLeft : 0) - 8;
        if (right - left < 360 && !placing)
        {
            left = 8;
            right = UiSize.X - 8;
        }
        float half = Math.Min(365, Math.Max(1, right - left) / 2);
        float offset = Math.Clamp(UiSize.X / 2, left + half, Math.Max(left + half, right - half)) - UiSize.X / 2;
        _uiFloating.OffsetLeft = offset - half;
        _uiFloating.OffsetRight = offset + half;
        if (ActiveTool == "room" && !IsLobbyTool && !IsSkyTool && MovingUtility == null)
        {
            var definition = Catalog.Get(ActiveDefinition);
            var name = definition.Service?.Name ?? definition.Name;
            _toolLabel.Text = $"{name}   ·   {definition.Width} × {definition.Height}   ·   {ExactMoney(definition.CostMinor)}";
        }
    }

    internal void ClearHudPlacement()
    {
        if (_hudHint?.Visible == true) _hudHint.Hide();
        _previewTool = null;
    }

    // Consume the production preview quote. No extra hit test, simulation
    // request or cost calculation is performed while drawing the HUD.
    internal bool HudPlacement(string title, CommandResult result, string details = "")
    {
        if (_hudHint == null || !UsesHudFeedback || Managing || AnalyticsOpen) return false;
        string status = result.Success ? IsPlanning ? "Plan" : "Ready" : "Blocked";
        string text = $"{status}  ·  {title}";
        // Fixed-size rooms already have the catalogue price in the tool strip.
        // Lobby width and utility relocation charges come from the live quote.
        if (result.CostMinor != 0 && (ActiveTool != "room" || IsLobbyTool || MovingUtility != null))
            text += "   ·   " + (result.CostMinor < 0 ? "Refund " : "") + ExactMoney(Math.Abs(result.CostMinor));
        string reason = details.Length != 0 ? details : result.Success ? "" : result.Message;
        if (reason.Length > 0) text += "\n" + reason;
        if (!_hudHint.Visible || _hudPreview.Text != text)
        {
            _hudPreview.Text = text;
            _hudPreview.AddThemeColorOverride("font_color", result.Success ? new Color("99efc4") : new Color("ffba9a"));
            _previewTool = ActiveTool;
            _hudHint.Show();
            _statusPanel.Hide();
        }
        return true;
    }
}
