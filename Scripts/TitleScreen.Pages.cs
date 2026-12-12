using Godot;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Game;

public partial class TitleScreen
{
    private VBoxContainer? _pageView;
    private VBoxContainer _body = null!;
    private Button _back = null!;
    private Label _progress = null!;
    private Theme _formTheme = null!;

    private void RemovePage()
    {
        if (_pageView == null) return;
        _fade?.Kill();
        RemoveChild(_pageView);
        _pageView.QueueFree();
        _pageView = null;
    }

    private void OpenPage(Page page, string heading)
    {
        RemovePage();
        _page = page;
        _home.Hide();
        _shade.Show();
        _formTheme = (Theme)GetParent<Control>().Theme.Duplicate();
        _formTheme.DefaultFontSize = TextSize(21);
        var focus = new StyleBoxFlat
        {
            BgColor = new("183b4e"), BorderColor = Mint, BorderWidthLeft = 4,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 7, ContentMarginBottom = 7
        };
        foreach (var type in new[] { "Button", "OptionButton", "CheckButton", "LineEdit" })
            _formTheme.SetStylebox("focus", type, focus);
        _formTheme.SetStylebox("focus", "HSlider", new StyleBoxFlat { BgColor = new("204557a0"), BorderColor = Mint, BorderWidthLeft = 3 });
        _formTheme.SetColor("font_focus_color", "Button", Mint);
        _formTheme.SetColor("font_color", "PopupMenu", White);
        _pageView = new VBoxContainer { Name = page.ToString(), Theme = _formTheme };
        _pageView.AddThemeConstantOverride("separation", 20);
        AddChild(_pageView);
        var header = Caption(heading, White, 74);
        header.AddThemeFontOverride("font", Main.PixelHeading);
        _pageView.AddChild(header);
        _pageView.AddChild(new ColorRect { Color = new("37576f"), CustomMinimumSize = new(0, 2) });
        var scroll = new ScrollContainer
        {
            Name = "Scroll", FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _pageView.AddChild(scroll);
        _body = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _body.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(_body);
        _back = new Button { Name = "Back", Text = "Back", CustomMinimumSize = new(0, 52),
            MouseDefaultCursorShape = CursorShape.PointingHand };
        if (page == Page.Credits) DistrictHints.Set(_back, "Use Up / Down or Page Up / Page Down to scroll");
        _back.Pressed += Back;
        _back.FocusEntered += _audio.PlayFocus;
        _pageView.AddChild(_back);
        Arrange();
        FadeIn(_pageView);
    }

    private void Paragraph(string text, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeColorOverride("font_color", color);
        _body.AddChild(label);
    }

    private void FocusForm(Control initial)
    {
        void Connect(Node node)
        {
            if (node is Control { FocusMode: FocusModeEnum.All } control && control != initial)
                control.FocusEntered += _audio.PlayFocus;
            if (node is BaseButton { Disabled: false } button) button.MouseDefaultCursorShape = CursorShape.PointingHand;
            foreach (var child in node.GetChildren()) Connect(child);
        }
        Connect(_body);
        initial.GrabFocus();
    }

    private void ShowSetup()
    {
        OpenPage(Page.Setup, "New Game");
        if (_error != null) Paragraph(_error, Warm);
        var first = DistrictSetup.Populate(_body, _locations, choice =>
        {
            if (_page != Page.Setup) return;
            _audio.PlayAccept();
            Begin(null, choice);
        });
        // Keep both exits visible when the large-text form needs to scroll.
        var start = _body.GetNode<Button>("StartGame");
        var actions = new HBoxContainer { Name = "SetupActions" };
        _pageView!.AddChild(actions);
        start.Reparent(actions, false);
        _back.Reparent(actions, false);
        start.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _back.CustomMinimumSize = new(160, 52);
        start.FocusEntered += _audio.PlayFocus;
        FocusForm(first);
    }

    private void ShowSettings(bool fullscreen = false)
    {
        _returnIndex = 3;
        _page = Page.Settings;
        _home.Hide();
        GetParent<Main>().OpenSettings(SettingsOrigin.Title, fullscreen);
    }

    internal void CloseSettings() => Back();
    internal void PreviewMotion(bool reduced) => _backdrop.ReducedMotion = reduced;
    internal void UpdateSettings(PlayerPrefs prefs)
    {
        PreviewMotion(prefs.ReducedMotion);
        _tagline.AddThemeColorOverride("font_color", prefs.HighContrast ? Colors.White : Soft);
        foreach (var b in _buttons)
        {
            b.AddThemeStyleboxOverride("normal", MenuStyle(prefs.HighContrast ? "041020ed" : "00000000"));
            b.AddThemeStyleboxOverride("focus", MenuStyle(prefs.HighContrast ? "084555" : "215154ac", true));
            b.AddThemeColorOverride("font_disabled_color", prefs.HighContrast ? new Color("c1d1e5") : new Color("8598af"));
        }
        Arrange();
    }

    private void ShowCredits()
    {
        OpenPage(Page.Credits, "Credits");
        Paragraph("VERTICAL DISTRICT", Mint);
        Paragraph("A tower management game by Grimdeath99. Built with Godot Engine and C#.", White);
        Paragraph("ART AND MUSIC", Mint);
        Paragraph("Original cutaway interiors, street scenes and pixel pictograms for Vertical District. The title theme, “After Five”, plays on synthesized piano, strings and bass.", Soft);
        Paragraph("TYPEFACES", Mint);
        Paragraph("Jersey 10 © 2023 The Soft Type Project Authors\nPixelify Sans © 2021 The Pixelify Sans Project Authors", White);
        Paragraph("Both fonts are distributed under the SIL Open Font License 1.1.", Soft);
        Paragraph("ENGINE", Mint);
        Paragraph(Engine.GetLicenseText(), Soft);
        Paragraph("FONT LICENSES", Mint);
        foreach (var file in new[] { "Jersey10-OFL.txt", "PixelifySans-OFL.txt" })
            Paragraph(Godot.FileAccess.GetFileAsString("res://Assets/Type/" + file), Soft);
        _back.GrabFocus();
    }

    private void ShowSaves()
    {
        OpenPage(Page.Saves, "Load Game");
        Paragraph("Looking for saved districts…", Soft);
        _back.GrabFocus();
        Discover();
    }

    private static string SlotLabel(DistrictSave save)
    {
        bool backup = save.FileName.EndsWith(".bak", StringComparison.OrdinalIgnoreCase);
        var name = backup ? save.FileName[..^4] : save.FileName;
        var label = name switch
        {
            "district.json" => "Manual save",
            "recovered.json" => "Recovered save",
            _ => "Autosave " + System.IO.Path.GetFileNameWithoutExtension(name).Split('-').Last()
        };
        return backup ? label + " backup" : label;
    }

    private void PopulateSaves()
    {
        if (_listing == null || _page != Page.Saves) return;
        foreach (var node in _body.GetChildren()) { _body.RemoveChild(node); node.QueueFree(); }
        if ((_error ?? _listing.Warning) is { } problem) Paragraph(problem, Warm);
        Button? first = null;
        if (_listing.Continue == null)
        {
            Paragraph(_listing.Entries.Count == 0 ? "No saved districts yet. Start a tower to create your first save."
                : "No compatible saves were found. Your files have been kept.", Soft);
            first = new Button { Name = "CreateDistrict", Text = "New Game", CustomMinimumSize = new(0, 55) };
            first.Pressed += () => { _error = null; _returnIndex = 1; _audio.PlayAccept(); ShowSetup(); };
            _body.AddChild(first);
        }
        foreach (var save in _listing.Entries)
        {
            var name = save.TowerName == null ? save.Location : save.TowerName + "  ·  " + save.Location;
            var button = new Button
            {
                Text = save.Usable ? $"{name}\n{save.Clock}   ·   Rank {save.Rank}\n{SlotLabel(save)}   ·   {save.SavedAt:g}"
                    : $"{SlotLabel(save)}   ·   {save.SavedAt:g}\n{save.Error}",
                Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Disabled = !save.Usable, FocusMode = save.Usable ? FocusModeEnum.All : FocusModeEnum.None,
                CustomMinimumSize = new(0, 104)
            };
            DistrictHints.Set(button, save.FileName);
            button.AddThemeColorOverride("font_disabled_color", Warm);
            button.Pressed += () =>
            {
                if (_page != Page.Saves || !save.Usable) return;
                _audio.PlayAccept();
                Begin(save, null);
            };
            _body.AddChild(button);
            if (save.Usable) first ??= button;
        }
        if (_listing.Entries.Any(e => e.Usable && e.FileName.EndsWith(".bak")))
            Paragraph("Opening a backup sends future manual saves to recovered.json.", Soft);
        FocusForm(first ?? _back);
    }

    private void ShowLoading(string text)
    {
        RemovePage();
        _page = Page.Loading;
        _home.Hide();
        _shade.Show();
        _pageView = new VBoxContainer { Name = "Loading", Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(_pageView);
        _pageView.AddChild(Caption(text, White, TextSize(28)));
        _progress = Caption("···", Mint, 46);
        _pageView.AddChild(_progress);
        Arrange();
        FadeIn(_pageView);
    }
}
