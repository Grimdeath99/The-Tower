using Godot;

namespace VerticalDistrict.Game;

public partial class SettingsControls
{
    private static readonly string[] Titles = ["Display", "Audio", "Controls & Camera", "Interface", "Saving & General", "Backgrounds", "CPU & performance"];
    private static readonly Color Mint = new("77e1d1"), Ink = new("f3f8ff"), Amber = new("ffce88");
    private readonly Button[] _tabs = new Button[Titles.Length];
    private readonly Dictionary<(string Id, int Slot), Button> _keys = new();
    private readonly List<Control> _fields = new();
    private PanelContainer _panel = null!;
    private ColorRect _veil = null!;
    private Label _dialogBody = null!, _dialogHeading = null!, _message = null!, _dirty = null!, _heading = null!;
    private Button _apply = null!, _reset = null!, _cancel = null!, _accept = null!, _decline = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _page = null!;
    private SettingsOrigin _origin;
    private bool Contrast => _store.Current.HighContrast;
    private Color Soft => Contrast ? Ink : new("b2c9dd");
    private Color Rule => Contrast ? new("81a8c0") : new("2a425c");
    private float _type = 1;
    private static readonly string[] ShortTitles = ["Display", "Audio", "Keys", "Interface", "Saving", "City", "CPU"];
    private readonly List<BoxContainer> _optionRows = [];
    private readonly Texture2D[] _symbols = new Texture2D[Titles.Length];
    private Button _interfaceButton = null!;
    private Control _shortcuts = null!, _originInfo = null!, _headerIcon = null!, _dialogBox = null!;
    private Label _title = null!;
    private ScrollContainer _navScroll = null!;
    private int ScaleText(int n) => Mathf.RoundToInt(n * _type);

    private void TypeSize(Control control, int size)
    {
        control.SetMeta("settings_type_size", size);
        control.AddThemeFontSizeOverride("font_size", Main.FontPixels(size, _type));
    }

    internal void FitInterface(Vector2 extent, float scale, float type)
    {
        if (_panel == null) return;
        bool retype = !Mathf.IsEqualApprox(type, _type);
        _type = type;
        Scale = Vector2.One * scale;
        Size = extent;
        if (retype)
            foreach (var control in FindChildren("*", "Control", true, false).OfType<Control>())
                if (control.HasMeta("settings_type_size"))
                    control.AddThemeFontSizeOverride("font_size", Main.FontPixels(control.GetMeta("settings_type_size").AsInt32(), _type));
        Arrange();
        // A category change can replace the focused row before containers finish sorting.
        Callable.From(RevealCurrentField).CallDeferred();
    }

    private void RevealCurrentField()
    {
        if (_closing || !IsInsideTree() || GetViewport().GuiGetFocusOwner() is not Control focus) return;
        if (_scroll.IsAncestorOf(focus)) _scroll.EnsureControlVisible(focus);
        if (_navScroll.IsAncestorOf(focus)) _navScroll.EnsureControlVisible(focus);
    }

    private static T Add<T>(Node parent, T child) where T : Node
    {
        parent.AddChild(child);
        return child;
    }

    private static T Stack<T>(Node parent, T box, int separation = 0) where T : BoxContainer
    {
        box.AddThemeConstantOverride("separation", separation);
        return Add(parent, box);
    }

    private static StyleBoxFlat Fill(Color color, Color border = default, int line = 0, int x = 0, int y = 0)
    {
        var style = new StyleBoxFlat { BgColor = color, BorderColor = border, AntiAliasing = false,
            ContentMarginLeft = x, ContentMarginRight = x, ContentMarginTop = y, ContentMarginBottom = y };
        style.SetBorderWidthAll(line);
        return style;
    }

    private PanelContainer Panel(Node parent, Color color, int x, int y, bool frame = false)
    {
        var panel = Add(parent, new PanelContainer());
        panel.AddThemeStyleboxOverride("panel", Fill(color, Contrast ? Ink : new("54758e"), frame ? 2 : 0, x, y));
        return panel;
    }

    private Label TextLine(Node parent, string text, int size, Color tint, bool heading = false, bool wrap = false)
    {
        var label = Add(parent, new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore });
        if (wrap)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        if (heading) label.AddThemeFontOverride("font", Main.HeadingFont);
        TypeSize(label, size);
        label.AddThemeColorOverride("font_color", tint);
        return label;
    }

    private void FocusRing(Control c) => c.AddThemeStyleboxOverride("focus",
        Fill(Colors.Transparent, Amber, 3));

    private void Skin(Button b, bool primary = false)
    {
        b.CustomMinimumSize = new(0, ScaleText(46));
        b.FocusMode = FocusModeEnum.All;
        b.MouseDefaultCursorShape = CursorShape.PointingHand;
        TypeSize(b, 21);
        b.AddThemeStyleboxOverride("normal", Fill(primary ? Mint : new("142b44"), primary ? Mint : Contrast ? Ink : new("466581"), 1, 16, 6));
        b.AddThemeStyleboxOverride("hover", Fill(primary ? new("b6f9ee") : new("224862"), Mint, 1, 16, 6));
        b.AddThemeStyleboxOverride("pressed", Fill(new("1d5360"), Mint, 2, 16, 6));
        b.AddThemeStyleboxOverride("disabled", Fill(new("17283a"), Rule, 1, 16, 6));
        b.AddThemeColorOverride("font_color", primary ? new("071a29") : Ink);
        b.AddThemeColorOverride("font_hover_color", primary ? new("071a29") : Colors.White);
        b.AddThemeColorOverride("font_pressed_color", Ink);
        b.AddThemeColorOverride("font_disabled_color", Contrast ? Soft : new("8096ac"));
        b.AddThemeColorOverride("font_focus_color", primary ? new("071a29") : Colors.White);
        FocusRing(b);
        if (primary)
        {
            var ring = Fill(Colors.Transparent, Amber, 3);
            ring.SetExpandMarginAll(4);
            b.AddThemeStyleboxOverride("focus", ring);
        }
    }

    private Button ActionButton(Node parent, string id, string label, Action action, bool primary = false)
    {
        var b = Add(parent, new Button { Name = id, Text = label });
        Skin(b, primary);
        b.Pressed += action;
        return b;
    }

    private void Line(Node parent, bool vertical = false) => Add(parent, new ColorRect {
        Color = Rule, CustomMinimumSize = vertical ? new(2, 0) : new(0, 2), MouseFilter = MouseFilterEnum.Ignore });

    private void BuildScreen(SettingsOrigin origin)
    {
        _origin = origin;
        var shade = Add(this, new ColorRect { Color = new(origin == SettingsOrigin.Title ? "06132373" : "020d1caa") });
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += Arrange;
        MakePanel();
    }

    private void StyleScreen()
    {
        foreach (Control part in new Control[] { _veil, _panel })
        {
            RemoveChild(part);
            part.QueueFree();
        }
        MakePanel();
    }

    private void MakePanel()
    {
        _menuScale = null!;
        var dark = new Color(Contrast ? "020918" : "0d1e33");
        _panel = Panel(this, dark, 2, 2, true);
        _panel.Name = "SettingsPanel";
        var root = Stack(_panel, new VBoxContainer());
        var header = Stack(Panel(root, new("122942"), 18, 8), new HBoxContainer(), 16);
        _headerIcon = Add(header, new TextureRect { Texture = Symbol(-1), Modulate = Mint, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        _title = TextLine(header, "SETTINGS", 56, Ink, true);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _dirty = TextLine(header, "Unapplied changes", 21, Amber);
        _dirty.Name = "Changes";
        _originInfo = TextLine(header, _origin == SettingsOrigin.Title ? "Title menu" : "Tower paused", 21, Soft);
        _interfaceButton = ActionButton(header, "InterfaceButton", "Interface  ·  F6", () => OpenSizing());
        _interfaceButton.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        DistrictHints.Set(_interfaceButton, "Adjust menu scale and text size");
        Line(root);
        var middle = Stack(root, new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill });
        var rail = Panel(middle, new(Contrast ? "020a14" : "0a192b"), 8, 8);
        _navScroll = Add(rail, new ScrollContainer { Name = "SettingsNavigation", FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled });
        var nav = Stack(_navScroll, new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill,
            SizeFlagsHorizontal = SizeFlags.ExpandFill }, 5);
        for (int i = 0; i < _tabs.Length; ++i)
        {
            var section = (Section)i;
            var tab = _tabs[i] = ActionButton(nav, "Tab" + section, Titles[i], () => Select(section));
            _symbols[i] ??= Symbol(i);
            tab.Icon = _symbols[i];
            DistrictHints.Set(tab, Titles[i]);
            tab.Alignment = HorizontalAlignment.Left;
            tab.CustomMinimumSize = new(ScaleText(344), ScaleText(54));
            tab.AddThemeConstantOverride("h_separation", 14);
            TypeSize(tab, 20);
        }
        Add(nav, new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        _shortcuts = Panel(nav, Colors.Transparent, 16, 8);
        var shortcuts = Stack(_shortcuts, new VBoxContainer(), 6);
        TextLine(shortcuts, "TAB   Move focus", 17, Soft);
        TextLine(shortcuts, "ESC   Cancel", 17, Soft);
        Line(middle, true);
        var body = Panel(middle, dark, 15, 9);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var area = Stack(body, new VBoxContainer(), 9);
        _heading = TextLine(area, "", 42, Ink, true, true);
        // The column can be one pixel wide during the first layout pass. Keep
        // words intact so the header cannot push the panel off the screen.
        _heading.AutowrapMode = TextServer.AutowrapMode.Word;
        Line(area);
        _scroll = Add(area, new ScrollContainer { Name = "Options", FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill });
        _page = Stack(_scroll, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        Line(root);
        var footer = Stack(Panel(root, new("0b192c"), 16, 9), new VBoxContainer(), 4);
        _message = TextLine(footer, "", 17, Mint, wrap: true);
        _message.Name = "Status";
        _message.HorizontalAlignment = HorizontalAlignment.Center;
        _message.Visible = false;
        var bar = Stack(footer, new HBoxContainer { Name = "ActionBar" }, 16);
        _reset = ActionButton(bar, "ResetCategory", "Reset Category", ResetCategory);
        Add(bar, new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _cancel = ActionButton(bar, "Cancel", "Cancel", Cancel);
        _apply = ActionButton(bar, "Apply", "Apply", Apply, true);
        _cancel.CustomMinimumSize = _apply.CustomMinimumSize = new(ScaleText(144), ScaleText(52));
        MakeDialog();
        Arrange();
    }

    private void Arrange()
    {
        if (_panel == null || Size.X < 1 || Size.Y < 1) return;
        bool compact = Size.X < ScaleText(1080) || Size.Y < ScaleText(560);
        bool shortPanel = Size.Y < ScaleText(610);
        _originInfo.Visible = _headerIcon.Visible = !compact;
        _interfaceButton.Visible = PerformanceOpen;
        _dirty.Text = compact ? "Edited" : "Unapplied changes";
        TypeSize(_title, compact ? 38 : 56);
        _shortcuts.Visible = !compact;
        _reset.Text = compact ? "Reset" : "Reset Category";
        _navScroll.CustomMinimumSize = new(ScaleText(compact ? 144 : 344), 0);
        for (int i = 0; i < _tabs.Length; ++i)
        {
            var tab = _tabs[i];
            tab.Text = compact ? ShortTitles[i] : Titles[i];
            tab.Icon = compact ? null : _symbols[i];
            tab.CustomMinimumSize = new(0, compact ? 38 : 54);
            tab.Alignment = compact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        }
        _heading.Visible = !shortPanel;
        _dialogBox.CustomMinimumSize = new(Math.Min(ScaleText(570), Size.X - 100), 0);
        FitPage(compact);
        var margin = compact ? new Vector2(12, 12) : new Vector2(56, 48);
        _panel.Size = new Vector2(1300 + (_type - 1) * 780, 766 + (_type - 1) * 360).Min(Size - margin);
        _panel.Position = ((Size - _panel.Size) / 2).Round();
    }

    private void Message(string text, bool error = false)
    {
        _message.Visible = text.Length > 0;
        _message.Text = error && text != "" ? "!  " + text : text;
        _message.AddThemeColorOverride("font_color", error ? Amber : Mint);
    }

    private void UpdateActions()
    {
        _apply.Disabled = !Dirty && !(_sizingShortcut && InterfaceActive);
        _dirty.Visible = Dirty;
    }

    private void Select(Section category)
    {
        if (category == Section.Interface && Draft.Cpu != _store.Current.Cpu)
        {
            Message("Apply your CPU changes before opening Interface.", true);
            _apply.GrabFocus();
            return;
        }
        if (category != _category)
        {
            PreviewDraftSize();
            _audio.PlayFocus();
        }
        if (category == Section.Interface && _openedFromCpu) _sizingShortcut = true;
        _category = category;
        Populate();
        _tabs[(int)category].GrabFocus();
    }

    private void Populate()
    {
        _heading.Text = Titles[(int)_category];
        for (int i = 0; i < _tabs.Length; i++)
        {
            var active = i == (int)_category;
            var style = Fill(active ? new("164151") : Colors.Transparent, Mint, 0, 16, 4);
            _tabs[i].AddThemeStyleboxOverride("hover", Fill(new("224862"), Mint, 1, 16, 6));
            if (active)
            {
                style.BorderWidthLeft = 5;
                _tabs[i].AddThemeStyleboxOverride("hover", style);
            }
            _tabs[i].AddThemeStyleboxOverride("normal", style);
            _tabs[i].AddThemeColorOverride("font_color", active ? Mint : Ink);
            _tabs[i].AddThemeColorOverride("icon_normal_color", active ? Mint : Soft);
        }
        _fields.Clear();
        _keys.Clear();
        _optionRows.Clear();
        _movingSlider = false;
        foreach (Node child in _page.GetChildren())
        {
            _page.RemoveChild(child);
            child.QueueFree();
        }
        _scroll.ScrollVertical = 0;
        switch (_category)
        {
            case Section.Display: DisplayPage(); break;
            case Section.Audio: AudioPage(); break;
            case Section.Controls: ControlsPage(); break;
            case Section.Interface: InterfacePage(); break;
            case Section.Saving: SavingPage(); break;
            case Section.Backgrounds: BackgroundsPage(); break;
            case Section.Performance: PerformancePage(); break;
        }
        Arrange();
        UpdateActions();
    }

    private void MakeDialog()
    {
        _veil = Add(this, new ColorRect { Color = new("010914c9"), Visible = false, Name = "Confirm" });
        _veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = Add(_veil, new CenterContainer());
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var box = Stack(Panel(center, new("10253c"), 34, 30, true), new VBoxContainer(), 19);
        _dialogBox = box;
        _dialogHeading = TextLine(box, "", 42, Ink, true);
        _dialogBody = TextLine(box, "", 22, Soft, wrap: true);
        var buttons = Stack(box, new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End }, 16);
        _decline = ActionButton(buttons, "DeclineChoice", "", Decline);
        _accept = ActionButton(buttons, "AcceptChoice", "", () =>
        {
            if (_overlay == Overlay.Trial) Commit();
            else if (_overlay == Overlay.Conflict) ReplaceBinding();
        }, true);
        _decline.CustomMinimumSize = _accept.CustomMinimumSize = new(ScaleText(155), ScaleText(50));
    }

    private void ShowDialog(Overlay overlay, Control origin, string heading, string body, string accept, string decline)
    {
        _overlay = overlay;
        _dialogOrigin = origin;
        _dialogHeading.Text = heading;
        _dialogBody.Text = body;
        _accept.Visible = accept.Length > 0;
        _accept.Text = accept;
        _decline.Text = decline;
        _veil.Show();
        _decline.GrabFocus();
    }

    private void Dismiss()
    {
        _overlay = Overlay.None;
        _capture = null;
        _veil.Hide();
        if (_dialogOrigin is { } origin && IsInstanceValid(origin)) origin.GrabFocus();
        _dialogOrigin = null;
    }

    private bool HandleNavigation(InputEventKey e, Key key)
    {
        if (key is Key.Pageup or Key.Pagedown && _overlay == Overlay.None)
        {
            _scroll.ScrollVertical += (key == Key.Pagedown ? 1 : -1) * (int)(_scroll.Size.Y * .85f);
            return true;
        }
        if (key is not (Key.Up or Key.Down or Key.Tab or Key.Left or Key.Right)) return false;
        var current = GetViewport().GuiGetFocusOwner();
        bool horizontal = key is Key.Left or Key.Right;
        if (_overlay != Overlay.None)
        {
            if (!_accept.Visible || current == _accept) _decline.GrabFocus();
            else _accept.GrabFocus();
            return true;
        }
        var tab = Array.IndexOf<Control>(_tabs, current!);
        if (tab >= 0 && key is Key.Up or Key.Down)
        {
            Select((Section)((tab + (key == Key.Up ? -1 : 1) + _tabs.Length) % _tabs.Length));
            return true;
        }
        if (current is HSlider && horizontal) return false;
        var order = new List<Control>(_tabs);
        order.AddRange(_fields.Where(c => c.IsVisibleInTree()));
        order.AddRange([_reset, _cancel, _apply]);
        if (_interfaceButton.Visible) order.Add(_interfaceButton);
        order.RemoveAll(c => c is BaseButton { Disabled: true } or HSlider { Editable: false });
        var index = order.IndexOf(current!);
        int step = key is Key.Up or Key.Left || (key == Key.Tab && e.ShiftPressed) ? -1 : 1;
        Control target = order[(index + step + order.Count) % order.Count];
        if (horizontal && tab >= 0) target = key == Key.Right ? order[_tabs.Length] : _tabs[tab];
        else if (horizontal && key == Key.Left && _fields.Contains(current!)) target = _tabs[(int)_category];
        target.GrabFocus();
        if (_fields.Contains(target)) _scroll.EnsureControlVisible(target);
        return true;
    }

    // One-bit category pictograms on a 14 x 14 grid.
    private static ImageTexture Symbol(int id)
    {
        int p = id == -1 ? 3 : 2;
        using var bitmap = Image.CreateEmpty(14*p, 14*p, false, Image.Format.Rgba8);
        void R(int x, int y, int w, int h, bool cut = false) =>
            bitmap.FillRect(new Rect2I(x*p,y*p,w*p,h*p), cut ? Colors.Transparent : Colors.White);
        switch (id)
        {
            case 0:
                R(0,1,14,9); R(1,2,12,6,true); R(6,10,2,2); R(3,12,8,1); break;
            case 1:
                R(0,5,4,4); R(3,4,2,6); R(5,2,2,10); R(9,5,1,4);
                R(11,3,1,2); R(12,5,1,4); R(11,9,1,2); break;
            case 2:
                R(0,3,14,9); R(1,4,12,7,true);
                for (int x = 2; x < 13; x+=2) { R(x,5,1,1); R(x,7,1,1); }
                R(4,9,6,1); break;
            case 3:
                R(5,0,4,3); R(1,4,12,2); R(5,6,4,3); R(4,9,2,2); R(8,9,2,2);
                R(3,11,2,3); R(9,11,2,3); break;
            case 4:
                R(1,1,10,12); R(11,3,2,10); R(4,1,6,4,true); R(7,1,2,3); R(3,8,8,4,true); break;
            case 5:
                R(0,1,14,12); R(1,2,12,10,true); R(9,3,2,2);
                for (int x = 1; x < 13; x++)
                {
                    int h = Math.Max(6 - Math.Abs(5 - x), 4 - Math.Abs(10 - x));
                    R(x,12-h,1,h);
                }
                break;
            case 6:
                R(2,2,10,10); R(3,3,8,8,true); R(5,5,4,4);
                for (int i = 4; i <= 10; i += 3)
                {
                    R(0,i,2,1); R(12,i,2,1); R(i,0,1,2); R(i,12,1,2);
                }
                break;
            case -1:
                for (int i = 0; i < 3; i++)
                {
                    int x = i == 1 ? 8 : 2 + i;
                    R(0,2+i*5,14,1); R(x,1+i*5,4,3); R(x+1,2+i*5,2,1,true);
                }
                break;
        }
        return ImageTexture.CreateFromImage(bitmap);
    }
}
