using Godot;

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
        _formTheme.DefaultFontSize = FontSize(21);
        var focus = new StyleBoxFlat
        {
            BgColor = new("183b4e"), BorderColor = Warm, BorderWidthLeft = 4,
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
        header.AddThemeFontOverride("font", Main.HeadingFont);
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
            if (node is OptionButton picker) ScalePicker(picker);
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
        Paragraph("Original cutaway interiors, street scenes and menu icons for Vertical District. The title theme, “After Five”, plays on synthesized piano, strings and bass.", Soft);
        Paragraph("TYPEFACES", Mint);
        Paragraph("The interface uses Godot’s built-in sans serif. The game also includes these typefaces under the SIL Open Font License 1.1.", Soft);
        Paragraph("Jersey 10 © 2023 The Soft Type Project Authors\nPixelify Sans © 2021 The Pixelify Sans Project Authors", White);
        Paragraph("ENGINE", Mint);
        Paragraph(Engine.GetLicenseText(), Soft);
        Paragraph("FONT LICENSES", Mint);
        foreach (var file in new[] { "Jersey10-OFL.txt", "PixelifySans-OFL.txt" })
            Paragraph(Godot.FileAccess.GetFileAsString("res://Assets/Type/" + file), Soft);
        _back.GrabFocus();
    }

    internal void OpenLoadFromHome()
    {
        if (_page == Page.Home && !_leaving) Activate(2);
    }

    private void ShowSaves()
    {
        RemovePage();
        _page = Page.Saves;
        _home.Hide();
        _shade.Hide();
        var key = DistrictInput.Label(DistrictInput.Get(_settings.Current.Bindings, "save_search", 0));
        _browser.Open(Back, loaded =>
        {
            _leaving = true;
            _enter(loaded.Game, loaded, null);
        }, key, listed: result =>
        {
            _scan = null;
            _listing = result;
            UpdateContinue();
        }, startNew: () =>
        {
            _error = null;
            _returnIndex = 1;
            ShowSetup();
        }, error: _error);
    }

    private void ShowLoading(string text)
    {
        RemovePage();
        _page = Page.Loading;
        _home.Hide();
        _shade.Show();
        _pageView = new VBoxContainer { Name = "Loading", Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(_pageView);
        var status = Caption(text, White, FontSize(28));
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _pageView.AddChild(status);
        _progress = Caption("···", Mint, 46);
        _pageView.AddChild(_progress);
        Arrange();
        FadeIn(_pageView);
    }
}
