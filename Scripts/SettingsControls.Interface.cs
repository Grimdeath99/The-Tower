using Godot;

namespace VerticalDistrict.Game;

public partial class SettingsControls
{
    internal bool InterfaceActive => _category == Section.Interface;
    private Main Game => GetParent<Main>();
    private bool _sizingShortcut, _movingSlider;
    private InterfaceChoice _draftSizing;
    private CheckButton _autoSize = null!;
    private HSlider _menuScale = null!, _textScale = null!;
    private Label _menuReadout = null!, _textReadout = null!, _sizingFit = null!;

    internal void OpenSizing(bool shortcut = false)
    {
        if (_overlay != Overlay.None || _closing) return;
        Select(Section.Interface);
        if (!InterfaceActive) return;
        _sizingShortcut |= shortcut;
        UpdateActions();
        _autoSize.GrabFocus();
        _scroll.ScrollVertical = 0;
    }

    internal void ShowSizingError() =>
        Message("Could not save vd_interface.cfg. Check that the profile is writable, then retry Apply or Cancel.", true);

    private void SizingControls()
    {
        _draftSizing = Game.CurrentSizing;
        var menu = Stack(Panel(_page, new("122d43"), 14, 8), new VBoxContainer(), 4);
        var menuHeader = Stack(menu, new HBoxContainer(), 10);
        TextLine(menuHeader, "Menu scale", 25, Ink, true);
        _menuReadout = TextLine(menuHeader, "", 20, Mint);
        _menuReadout.Name = "MenuReadout";
        Add(menuHeader, new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _autoSize = Add(menuHeader, new CheckButton { Text = "Auto", Name = "InterfaceAuto" });
        Skin(_autoSize);
        _autoSize.AddThemeIconOverride("checked", SwitchIcon(true));
        _autoSize.AddThemeIconOverride("unchecked", SwitchIcon(false));
        _fields.Add(_autoSize);
        _menuScale = SizingRow(menu, "MenuScale", 0, InterfaceChoice.Steps.Length - 1, 1);
        _sizingFit = TextLine(menu, "", 16, Soft, wrap: true);
        _sizingFit.Name = "FittedSize";
        Line(_page);

        var type = Stack(Panel(_page, new("122d43"), 14, 8), new VBoxContainer(), 4);
        var textHeader = Stack(type, new HBoxContainer(), 10);
        TextLine(textHeader, "Text size", 25, Ink, true);
        _textReadout = TextLine(textHeader, "", 20, Mint);
        _textReadout.Name = "TextReadout";
        _textScale = SizingRow(type, "TextScale", 100, 150, 10);
        TextLine(type, "Enlarge text without changing your menu preference.", 16, Soft, wrap: true);
        Line(_page);

        var preview = Stack(Panel(_page, new("102e35"), 14, 10), new VBoxContainer(), 4);
        TextLine(preview, "TYPE PREVIEW", 14, Mint);
        TextLine(preview, "Sky Lobby", 26, Ink, true);
        TextLine(preview, "Change here for the express elevator to the upper floors.", 17, Ink, wrap: true);
        TextLine(_page, "Tab to move   ·   Arrow keys to adjust   ·   Ctrl / Cmd + Enter to apply", 15, Soft, wrap: true);

        _autoSize.Toggled += auto =>
        {
            _draftSizing = _draftSizing with { Menu = auto ? 0 : _draftSizing.Requested(GetViewportRect().Size) };
            PreviewDraftSize();
        };
        _menuScale.ValueChanged += _ => StageSliderChange();
        _textScale.ValueChanged += _ => StageSliderChange();
        UpdateSizingControls();
    }

    private HSlider SizingRow(VBoxContainer card, string name, int min, int max, int step)
    {
        var row = Stack(card, new HBoxContainer(), 10);
        var slider = new HSlider
        {
            Name = name, MinValue = min, MaxValue = max, Step = step, TickCount = 1 + (max - min) / step,
            CustomMinimumSize = new(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Scrollable = false, FocusMode = FocusModeEnum.All
        };
        slider.AddThemeStyleboxOverride("slider", Fill(new("081627"), new("365573"), 1, 0, 4));
        slider.AddThemeStyleboxOverride("grabber_area", Fill(new("359dcc"), new("7cd9ff"), 1, 0, 4));
        slider.AddThemeStyleboxOverride("grabber_area_highlight", Fill(new("51bce6"), new("b0eaff"), 1, 0, 4));
        StyleSliderThumb(slider);
        FocusRing(slider);
        var down = ActionButton(row, name + "Down", "−", () => slider.Value -= step);
        Add(row, slider);
        var up = ActionButton(row, name + "Up", "+", () => slider.Value += step);
        _fields.AddRange([down, slider, up]);
        foreach (var button in new[] { down, up })
        {
            button.CustomMinimumSize = new(52, 40);
            TypeSize(button, 19);
        }
        slider.DragStarted += () => _movingSlider = true;
        slider.DragEnded += _ => { _movingSlider = false; PreviewDraftSize(); };
        return slider;
    }

    private void StageSliderChange()
    {
        _draftSizing = new(_autoSize.ButtonPressed ? 0 : InterfaceChoice.Steps[(int)_menuScale.Value], (int)_textScale.Value);
        UpdateSizingReadout();
        // Track clicks emit ValueChanged just before DragStarted. Keep the track still until release.
        Callable.From(PreviewDraftSize).CallDeferred();
    }

    private void PreviewDraftSize()
    {
        if (_movingSlider || _closing || !InterfaceActive || !IsInsideTree() || _draftSizing == Game.CurrentSizing) return;
        Message("");
        Game.PreviewSizing(_draftSizing);
        UpdateActions();
    }

    private void UpdateSizingReadout()
    {
        int requested = _draftSizing.Requested(GetViewportRect().Size);
        _menuReadout.Text = $"{requested}%";
        _textReadout.Text = $"{_draftSizing.Text}%";
        float fitted = _draftSizing.Fit(GetViewportRect().Size) * 100;
        bool fit = fitted < requested - .01f;
        _sizingFit.Text = fit ? $"Fitted to {fitted:0.#}% for this window. Your choice stays at {requested}%."
            : _draftSizing.Menu == 0 ? "Turn off Auto to set a menu scale." : "Menu scale includes all buttons, panels and type.";
        _sizingFit.AddThemeColorOverride("font_color", fit ? Amber : Soft);
    }

    private void UpdateSizingControls()
    {
        if (!InterfaceActive || _movingSlider || _menuScale == null) return;
        bool auto = _draftSizing.Menu == 0;
        _autoSize.SetPressedNoSignal(auto);
        _menuScale.SetValueNoSignal(Array.IndexOf(InterfaceChoice.Steps, _draftSizing.Requested(GetViewportRect().Size)));
        _textScale.SetValueNoSignal(_draftSizing.Text);
        _menuScale.Editable = !auto;
        _menuScale.MouseDefaultCursorShape = auto ? CursorShape.Arrow : CursorShape.PointingHand;
        _textScale.MouseDefaultCursorShape = CursorShape.PointingHand;
        _menuScale.FocusMode = auto ? FocusModeEnum.None : FocusModeEnum.All;
        foreach (var slider in new[] { _menuScale, _textScale })
        {
            var row = slider.GetParent();
            row.GetChild<Button>(0).Disabled = !slider.Editable || slider.Value <= slider.MinValue;
            row.GetChild<Button>(2).Disabled = !slider.Editable || slider.Value >= slider.MaxValue;
        }
        UpdateSizingReadout();
    }
}
