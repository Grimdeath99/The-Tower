using Godot;

namespace VerticalDistrict.Game;

public partial class SettingsControls
{
    private HBoxContainer Row(string title, string detail = "")
    {
        if (_page.GetChildCount() != 0) Line(_page);
        var row = Stack(Panel(_page, Colors.Transparent, 6, PerformanceOpen ? 4 : 12), new BoxContainer(), 16);
        _optionRows.Add(row);
        row.CustomMinimumSize = new(0, ScaleText(detail.Length == 0 ? 50 : PerformanceOpen ? 57 : 64));
        var words = Stack(row, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter }, 3);
        TextLine(words, title, 23, Ink, wrap: true);
        if (detail.Length > 0) TextLine(words, detail, 17, Soft, wrap: true);
        return Stack(row, new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter }, 12);
    }

    private void FitPage(bool compact)
    {
        UpdateSizingControls();
        foreach (var row in _optionRows)
        {
            row.Vertical = compact;
            row.AddThemeConstantOverride("separation", compact ? 6 : 16);
        }
        foreach (var control in _fields)
        {
            if (control is OptionButton menu)
            {
                menu.CustomMinimumSize = new(ScaleText(319), 49);
                var popup = menu.GetPopup();
                popup.ContentScaleFactor = Scale.X;
                popup.AddThemeFontSizeOverride("font_size", Main.FontPixels(20, _type));
                var max = (Vector2I)(GetViewportRect().Size * .85f);
                if (menu == _reserve) max.Y = Math.Min(max.Y, (int)(360 * Scale.X));
                popup.MaxSize = max;
            }
            else if (control is HSlider slider)
                slider.CustomMinimumSize = new(ScaleText(244), 39);
            else if (control.Name.ToString().StartsWith("Key_", StringComparison.Ordinal))
                control.CustomMinimumSize = new(ScaleText(175), 47);
        }
    }

    private void Note(string text)
    {
        var box = Panel(_page, new("122d43"), 16, 13);
        TextLine(box, text, 18, Soft, wrap: true);
    }

    private OptionButton Picker(string id, string title, string detail, string[] choices, int current, Action<int> change)
    {
        var menu = Add(Row(title, detail), new OptionButton { Name = id, FitToLongestItem = false,
            SizeFlagsVertical = SizeFlags.ShrinkCenter });
        Skin(menu);
        menu.CustomMinimumSize = new(ScaleText(319), ScaleText(49));
        foreach (var choice in choices) menu.AddItem(choice);
        menu.Selected = Math.Max(0, current);
        var popup = menu.GetPopup();
        popup.AddThemeFontSizeOverride("font_size", Main.FontPixels(20, _type));
        popup.AddThemeConstantOverride("v_separation", 13);
        menu.ItemSelected += choice => change((int)choice);
        _fields.Add(menu);
        return menu;
    }

    private void Toggle(string id, string title, string detail, bool current, Action<bool> change)
    {
        var toggle = Add(Row(title, detail), new CheckButton { Name = id, ButtonPressed = current,
            Text = current ? "On" : "Off", SizeFlagsVertical = SizeFlags.ShrinkCenter });
        Skin(toggle);
        toggle.CustomMinimumSize = new(ScaleText(144), ScaleText(47));
        toggle.AddThemeIconOverride("checked", SwitchIcon(true));
        toggle.AddThemeIconOverride("unchecked", SwitchIcon(false));
        toggle.Toggled += value =>
        {
            toggle.Text = value ? "On" : "Off";
            change(value);
        };
        _fields.Add(toggle);
    }

    private readonly Dictionary<string, Texture2D> _controlIcons = new();

    private Texture2D ControlIcon(string type, string name, string svg)
    {
        if (_controlIcons.TryGetValue(name, out var cached)) return cached;
        using var image = new Image();
        return _controlIcons[name] = image.LoadSvgFromString(svg) == Error.Ok
            ? ImageTexture.CreateFromImage(image) : GetThemeIcon(name, type);
    }

    private Texture2D SwitchIcon(bool on) => ControlIcon("CheckButton", on ? "checked" : "unchecked", $"""
        <svg xmlns="http://www.w3.org/2000/svg" width="44" height="22">
            <rect width="44" height="22" rx="11" fill="#{(on ? Mint.ToHtml(false) : "6a7e98")}"/>
            <circle cx="{(on ? 33 : 11)}" cy="11" r="8" fill="#{(on ? "092234" : "ffffff")}"/>
        </svg>
        """);

    private void StyleSliderThumb(HSlider slider)
    {
        Texture2D Thumb(bool disabled) => ControlIcon("HSlider", disabled ? "grabber_disabled" : "grabber", $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="18" height="24">
                <rect width="18" height="24" rx="8" fill="#{(disabled ? "7a92a8" : Ink.ToHtml(false))}"/>
                <rect x="7" y="5" width="4" height="14" rx="2" fill="#{(disabled ? "284258" : "326076")}"/>
            </svg>
            """);
        slider.TextureFilter = TextureFilterEnum.Linear;
        var icon = Thumb(false);
        slider.AddThemeIconOverride("grabber", icon);
        slider.AddThemeIconOverride("grabber_highlight", icon);
        slider.AddThemeIconOverride("grabber_disabled", Thumb(true));
    }

    private HSlider RangeRow(string id, string title, string detail, double min, double max, double step,
        double current, Func<double,string> format, Action<double> change)
    {
        var row = Row(title, detail);
        var slider = Add(row, new HSlider { Name = id, MinValue = min, MaxValue = max, Step = step, Value = current,
            CustomMinimumSize = new(ScaleText(244), ScaleText(39)), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            Scrollable = false, FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand });
        FocusRing(slider);
        slider.AddThemeStyleboxOverride("slider", Fill(new("38536b"), default, 0, 3, 4));
        slider.AddThemeStyleboxOverride("grabber_area", Fill(Mint, default, 0, 3, 4));
        slider.AddThemeStyleboxOverride("grabber_area_highlight", Fill(new("a0fff0"), default, 0, 3, 4));
        StyleSliderThumb(slider);
        var value = TextLine(row, format(current), 21, Mint);
        value.CustomMinimumSize = new(ScaleText(87), 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        slider.ValueChanged += amount =>
        {
            amount = Math.Round(amount, 4);
            value.Text = format(amount);
            change(amount);
        };
        _fields.Add(slider);
        return slider;
    }

    // Structural changes wait for the originating popup or toggle to finish handling its event.
    private void Rebuild(string id)
    {
        var owner = _category;
        Callable.From(() =>
        {
            if (_closing || owner != _category || !IsInsideTree()) return;
            Populate();
            _fields.FirstOrDefault(c => c.Name == id)?.GrabFocus();
        }).CallDeferred();
    }

    private void DisplayPage()
    {
        if (DistrictDisplay.Available)
        {
            if (DistrictDisplay.MonitorCount > 1)
            {
                var outputs = Enumerable.Range(-1, DistrictDisplay.MonitorCount + 1).Select(DistrictDisplay.MonitorName).ToArray();
                Picker("Monitor", "Display", "Automatic follows the current window.", outputs, Draft.Monitor + 1, i =>
                {
                    int output = i - 1;
                    Edit(DistrictDisplay.ValidSize(output, Draft.WindowWidth, Draft.WindowHeight)
                        ? Draft with { Monitor = output } : Draft with { Monitor = output, WindowWidth = 0, WindowHeight = 0 });
                    Rebuild("Monitor");
                });
            }
            Picker("WindowMode", "Window mode", Draft.Fullscreen ? "Uses the desktop resolution." : "Play in a resizable window.",
                ["Windowed", "Borderless Fullscreen"], Draft.Fullscreen ? 1 : 0,
                i => { Edit(Draft with { Fullscreen = i == 1 }); Rebuild("WindowMode"); });
            if (!Draft.Fullscreen)
            {
                var sizes = DistrictDisplay.Sizes(Draft.Monitor).ToArray();
                Picker("WindowSize", "Window size", "Automatic fits the available desktop.",
                    sizes.Select(v => v == Vector2I.Zero ? "Automatic" : $"{v.X} × {v.Y}").ToArray(),
                    Array.IndexOf(sizes, new Vector2I(Draft.WindowWidth, Draft.WindowHeight)),
                    i => Edit(Draft with { WindowWidth = sizes[i].X, WindowHeight = sizes[i].Y }));
            }
        }
        else Note("Open the game in a separate window to change its size and display mode.");
        if (DistrictDisplay.VSyncAvailable)
            Toggle("VSync", "VSync", "Match drawing to the display refresh.", Draft.VSync, v => Edit(Draft with { VSync = v }));
        int[] limits = [30, 60, 120, 144, 0];
        var cpuKey = DistrictInput.Label(DistrictInput.Get(Draft.Bindings, "performance", 0));
        Picker("FrameLimit", "Frame rate limit", $"The lower limit applies. The CPU profile allows up to {Draft.Cpu.Limits(DistrictProcessors.Available).Fps} FPS. Open CPU & performance here or press {cpuKey} in play.",
            limits.Select(i => i == 0 ? "Use CPU profile" : $"{i} FPS").ToArray(), Array.IndexOf(limits, Draft.FrameLimit),
            i => Edit(Draft with { FrameLimit = limits[i] }));
        if (DistrictDisplay.Available) Note($"Confirm window changes within {_display.ConfirmationSeconds} seconds to keep them.");
    }

    private static string Percent(double value) => $"{Math.Round(value * 100)}%";
    private void AudioPage()
    {
        RangeRow("MasterVolume", "Master", "All game audio.", 0, 1, .01, Draft.MasterVolume, Percent,
            v => Edit(Draft with { MasterVolume = v }, true));
        RangeRow("MusicVolume", "Music", "Title screen soundtrack.", 0, 1, .01, Draft.MusicVolume, Percent,
            v => Edit(Draft with { MusicVolume = v }, true));
        RangeRow("EffectsVolume", "Sound effects", "Construction and gameplay cues.", 0, 1, .01, Draft.Volume, Percent,
            v => Edit(Draft with { Volume = v }, true));
        RangeRow("InterfaceVolume", "Interface", "Menu navigation and selection.", 0, 1, .01, Draft.InterfaceVolume, Percent,
            v => Edit(Draft with { InterfaceVolume = v }, true));
        var test = ActionButton(Row("Sound check", "Preview a construction sound."), "TestSound", "Play sound", _audio.PlayTest);
        test.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _fields.Add(test);
    }

    private void ControlsPage()
    {
        RangeRow("PanSpeed", "Keyboard pan speed", "Camera pixels per second.", 100, 1200, 10, Draft.PanSpeed,
            v => $"{v}", v => Edit(Draft with { PanSpeed = (int)v }));
        RangeRow("DragSensitivity", "Drag sensitivity", "Middle-button camera movement.", .25, 3, .05, Draft.DragSensitivity,
            Percent, v => Edit(Draft with { DragSensitivity = v }));
        RangeRow("ZoomSensitivity", "Zoom sensitivity", "Mouse wheel and zoom keys.", .25, 3, .05, Draft.ZoomSensitivity,
            Percent, v => Edit(Draft with { ZoomSensitivity = v }));
        Toggle("EdgeScroll", "Edge scrolling", "Pan near the edges of the tower view.", Draft.EdgeScroll,
            v => { Edit(Draft with { EdgeScroll = v }); Rebuild("EdgeScroll"); });
        if (Draft.EdgeScroll)
            RangeRow("EdgeSpeed", "Edge speed", "Camera pixels per second.", 100, 1200, 10, Draft.EdgeSpeed,
                v => $"{v}", v => Edit(Draft with { EdgeSpeed = (int)v }));
        Note($"Select a shortcut and press a key. Save, load, quick save and search also accept {DistrictInput.CommandLabel} combinations. Escape cancels. Lobby height keys take priority while building a lobby.");
        var header = Row("Keyboard shortcuts");
        foreach (var text in new[] { "Primary", "Secondary" })
        {
            var label = TextLine(header, text, 18, Soft);
            label.CustomMinimumSize = new(ScaleText(175), 0);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        foreach (var action in DistrictInput.Actions)
        {
            var row = Row(action.Label);
            for (int i = 0; i < 2; i++)
            {
                int slot = i;
                var key = DistrictInput.Get(Draft.Bindings, action.Id, slot);
                var b = Add(row, new Button { Name = $"Key_{action.Id}_{slot}", Text = DistrictInput.Label(key) });
                Skin(b);
                b.CustomMinimumSize = new(ScaleText(175), ScaleText(47));
                b.Pressed += () => Listen(b, action.Id, action.Label, slot);
                _keys[(action.Id, slot)] = b;
                _fields.Add(b);
            }
        }
    }

    private void InterfacePage()
    {
        SizingControls();
        var delay = RangeRow("TooltipDelay", "Tooltip delay", "Hover over the slider after Apply.", .1, 2, .1,
            Draft.TooltipDelay, v => $"{v:0.0} s", v => Edit(Draft with { TooltipDelay = v }));
        DistrictHints.Set(delay, "Tooltips use your applied delay.");
        Toggle("ReducedMotion", "Reduced motion", "Limit scenery motion, still the title and reduce fades.", Draft.ReducedMotion,
            v => Edit(Draft with { ReducedMotion = v }, true));
        Toggle("HighContrast", "Enhanced contrast", "Brighter labels, borders and focus outlines.", Draft.HighContrast,
            v => Edit(Draft with { HighContrast = v }));
    }

    private void BackgroundsPage()
    {
        Picker("BackgroundQuality", "Background quality", "Lower settings draw fewer effects.",
            ["Low", "Medium", "High"], Draft.BackgroundQuality,
            v => Edit(Draft with { BackgroundQuality = v }, true));
        Toggle("AmbientAnimation", "Ambient animation", "Move clouds, water and distant traffic.",
            Draft.AmbientAnimation, v => Edit(Draft with { AmbientAnimation = v }, true));
        Toggle("BackgroundParallax", "Background parallax", "Shift distant layers as you pan the camera.",
            Draft.BackgroundParallax, v => Edit(Draft with { BackgroundParallax = v }, true));
        Toggle("DecorativeWeather", "Decorative weather", "Show local changes in cloud cover, mist and rain.",
            Draft.DecorativeWeather, v => Edit(Draft with { DecorativeWeather = v }, true));
        Note(Draft.ReducedMotion
            ? "Reduced motion limits animation. Change it in Interface & Accessibility. Daylight still follows tower time."
            : "Daylight follows the tower clock. Choose Reduced motion in Interface & Accessibility to limit movement throughout the game.");
    }

    private void SavingPage()
    {
        Toggle("AutosaveEnabled", "Autosave", "Save your tower while you play.", Draft.AutosaveEnabled,
            v => { Edit(Draft with { AutosaveEnabled = v }); Rebuild("AutosaveEnabled"); });
        if (Draft.AutosaveEnabled)
        {
            RangeRow("AutosaveMinutes", "Interval", "Real minutes of active play at any speed.", 1, 60, 1, Draft.AutosaveMinutes,
                v => $"{v} min", v => Edit(Draft with { AutosaveMinutes = (int)v }));
            RangeRow("AutosaveSlots", "Rotating autosaves", "Copies to keep per tower.", 1, 10, 1, Draft.AutosaveSlots,
                v => $"{v}", v => Edit(Draft with { AutosaveSlots = (int)v }));
        }
        Note("The timer stops during pauses, dialogs and loading. Reducing the rotation leaves older files on disk. Manual saves and quick saves stay separate.");
    }
}
