using Godot;
using System.IO;

namespace VerticalDistrict.Game;

public partial class Main
{
    private InterfaceChoice _appliedSizing, _previewSizing;
    private string? _sizingPath;
    private Control _uiRoot = null!, _uiStage = null!, _uiSidebar = null!, _uiProperty = null!;
    private VBoxContainer _uiFloating = null!;
    private bool _resizingUi;
    internal bool InterfaceOpen => _settingsScreen?.InterfaceActive == true;
    internal InterfaceChoice AppliedSizing => _appliedSizing;
    internal InterfaceChoice CurrentSizing => _previewSizing;
    internal bool SizingDirty => _previewSizing != _appliedSizing;
    internal Vector2 UiSize { get; private set; }
    internal float UiScale { get; private set; } = 1;
    internal float UiTextFactor => _previewSizing.Text / 100f;

    private void InitializeInterfaceProfile()
    {
        var args = OS.GetCmdlineUserArgs();
        _sizingPath = args.Contains("--title-smoke") || args.Contains("--settings-smoke") || RestartProfile != Guid.Empty
            ? Path.Combine(_saveDirectory, "vd_interface.cfg")
            : args.Contains("--construction-smoke") ? null : "user://vd_interface.cfg";
        // Carry over a larger legacy text preference until the first explicit size choice.
        _previewSizing = _appliedSizing = _sizingPath != null && !Godot.FileAccess.FileExists(_sizingPath) && Preferences.TextSize > DesignTextSize
            ? new InterfaceChoice(0, 10 * (int)Math.Round(Preferences.TextSize * 10d / DesignTextSize))
            : InterfaceChoice.Read(_sizingPath);
        _textScaleTree = GetTree();
        _textScaleTree.NodeAdded += ScaleAddedInterfaceNode;
        UpdateSizingMetrics();
        ApplyInterfaceTextSize(ScaledBaseSize());
        GetViewport().SizeChanged += ResizeInterface;
    }

    private int ScaledBaseSize() => (int)Math.Round(DesignTextSize * UiTextFactor, MidpointRounding.AwayFromZero);

    private void UpdateSizingMetrics()
    {
        var viewport = GetViewportRect().Size.Max(Vector2.One);
        UiScale = _previewSizing.Fit(viewport);
        UiSize = (viewport / UiScale).Round();
    }

    private void ResizeInterface()
    {
        if (_resizingUi || !IsInsideTree()) return;
        _resizingUi = true;
        try
        {
            UpdateSizingMetrics();
            if (_uiRoot != null)
            {
                _uiRoot.Scale = Vector2.One * UiScale;
                _uiRoot.Size = UiSize;
            }
            if (_textFactor != UiTextFactor) ApplyInterfaceTextSize(ScaledBaseSize());
            FitTitleAndSettings();
            if (_initialized)
            {
                FitAdaptiveHud();
                FitAdaptiveReports();
                RefreshPlacementHud();
                Canvas.QueueRedraw();
            }
            foreach (var window in GetChildren().OfType<Window>().Where(w => w.Visible))
                FitInterfaceWindow(window);
        }
        finally { _resizingUi = false; }
    }

    private bool HandleInterfaceKey(InputEventKey key)
    {
        if (SettingsActive || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return false;
        if (_initialized ? BlocksWorldInput : !CanOpenTitleInterface) return false;
        bool command = key.CtrlPressed || key.MetaPressed;
        if (!command && !key.AltPressed && !key.ShiftPressed && key.Keycode == Key.F6)
        {
            OpenInterfaceMenu();
            return true;
        }
        if (!command || !_initialized || key.AltPressed) return false;
        int direction = key.Keycode switch
        {
            Key.Equal or Key.Plus or Key.KpAdd => 1,
            Key.Minus or Key.KpSubtract => -1,
            Key.Key0 or Key.Kp0 => 0,
            _ => int.MinValue
        };
        if (direction == int.MinValue) return false;
        var choice = direction == 0 ? _appliedSizing with { Menu = 0 } : _appliedSizing.Step(GetViewportRect().Size, direction);
        if (!choice.TrySave(_sizingPath))
        {
            PreviewSizing(choice);
            OpenInterfaceMenu();
            _settingsScreen?.ShowSizingError();
            return true;
        }
        _appliedSizing = _previewSizing = choice;
        ResizeInterface();
        return true;
    }

    private void OpenInterfaceMenu()
    {
        if (SettingsActive || _browser.Visible) return;
        var origin = !_initialized ? SettingsOrigin.Title : _menu.Visible ? SettingsOrigin.Pause : SettingsOrigin.Gameplay;
        OpenSettings(origin, sizing: true);
    }

    internal void PreviewSizing(InterfaceChoice choice)
    {
        if (_previewSizing == choice) return;
        _previewSizing = choice;
        ResizeInterface();
    }

    internal bool SaveSizing()
    {
        if (!SizingDirty) return true;
        if (!_previewSizing.TrySave(_sizingPath)) return false;
        _appliedSizing = _previewSizing;
        return true;
    }

    internal void CancelSizing() => PreviewSizing(_appliedSizing);
}
