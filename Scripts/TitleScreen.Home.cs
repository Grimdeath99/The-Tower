using Godot;

namespace VerticalDistrict.Game;

public partial class TitleScreen
{
    private Control _home = null!, _brand = null!;
    private Label _tagline = null!, _version = null!, _summary = null!, _warning = null!;
    private readonly Button[] _buttons = new Button[6];
    private readonly string[] _captions = ["Continue", "New Game", "Load Game", "Settings", "Credits", "Quit"];
    private float _textFactor = 1;

    private int TextSize(int size) => Mathf.RoundToInt(size * _textFactor);
    private int FontSize(int size) => Main.FontPixels(size, _textFactor);

    internal void FitInterface(Vector2 extent, float scale, float type)
    {
        if (_home == null) return;
        _textFactor = type;
        Scale = Vector2.One * scale;
        Size = extent;
        _backdrop.Scale = Vector2.One / scale;
        _backdrop.Size = GetViewportRect().Size;
        Arrange();
        if (_pageView != null && _page == Page.Setup)
        {
            foreach (var picker in _body.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>())
                ScalePicker(picker);
            if (GetViewport().GuiGetFocusOwner() is Control field && _body.IsAncestorOf(field))
                _body.GetParent<ScrollContainer>().CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, field);
        }
    }

    private void ScalePicker(OptionButton picker)
    {
        picker.FitToLongestItem = false;
        picker.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var popup = picker.GetPopup();
        popup.ContentScaleFactor = Scale.X;
        popup.AddThemeFontSizeOverride("font_size", FontSize(21));
        popup.MaxSize = (Vector2I)(GetViewportRect().Size * .85f);
    }

    private static Label Caption(string text, Color color, int size)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private void BuildHome()
    {
        _home = new Control { Name = "Home" };
        AddChild(_home);
        _home.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _brand = new Control { Name = "Wordmark", MouseFilter = MouseFilterEnum.Ignore,
            TextureFilter = TextureFilterEnum.Linear };
        _brand.Draw += PaintBrand;
        _home.AddChild(_brand);
        _tagline = Caption("Build a city. One floor at a time.", Soft, 24);
        _home.AddChild(_tagline);
        for (int i = 0; i < _buttons.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Name = _captions[i].Replace(" ", ""), Text = _captions[i], Icon = MenuIcon(i),
                Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.All,
                MouseDefaultCursorShape = CursorShape.PointingHand
            };
            _buttons[i] = button;
            _home.AddChild(button);
            button.AddThemeConstantOverride("h_separation", 22);
            button.AddThemeColorOverride("font_color", White);
            button.AddThemeColorOverride("icon_normal_color", new Color("a9bfd5"));
            button.AddThemeColorOverride("font_disabled_color", new Color("8598af"));
            button.AddThemeColorOverride("icon_disabled_color", new Color("788aa0"));
            foreach (var state in new[] { "focus", "hover", "pressed", "hover_pressed" })
            {
                button.AddThemeColorOverride($"font_{state}_color", state == "pressed" ? White : Mint);
                button.AddThemeColorOverride($"icon_{state}_color", Mint);
            }
            button.AddThemeStyleboxOverride("normal", MenuStyle("00000000"));
            button.AddThemeStyleboxOverride("disabled", MenuStyle("00000000"));
            button.AddThemeStyleboxOverride("hover", MenuStyle("21425cb0"));
            button.AddThemeStyleboxOverride("pressed", MenuStyle("387582ef", true));
            button.AddThemeStyleboxOverride("focus", MenuStyle("215154ac", true));
            button.FocusEntered += () => { if (_hasNavigated) _audio.PlayFocus(); };
            button.Draw += () =>
            {
                if (button.Disabled || !button.HasFocus()) return;
                var center = new Vector2(button.Size.X - 30, (int)button.Size.Y / 2);
                for (int y = -2; y <= 2; y++)
                    button.DrawRect(new Rect2(center + new Vector2(3 - 3 * Math.Abs(y), y * 3 - 1), new(5, 3)), Mint);
            };
            button.Pressed += () => Activate(index);
        }
        _summary = Caption("", Soft, 18);
        _summary.Name = "ContinueDetails";
        _summary.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _home.AddChild(_summary);
        _warning = Caption("", Warm, 18);
        _warning.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _home.AddChild(_warning);
        var version = ProjectSettings.GetSetting("application/config/version", "").AsString();
        _version = Caption(version.Length == 0 ? "" : "v" + version, new("839bb5"), 17);
        _home.AddChild(_version);
    }

    private static StyleBoxFlat MenuStyle(string fill, bool active = false) => new()
    {
        BgColor = new(fill), BorderColor = Warm, BorderWidthLeft = active ? 5 : 0,
        ContentMarginLeft = 24, ContentMarginRight = 42, ContentMarginTop = 0, ContentMarginBottom = 0
    };

    private void PaintBrand()
    {
        // Fit the wider line first, then track both words to the same width.
        // Measuring individual letters matches the advances used by DrawString below.
        var font = Main.HeadingFont;
        (string Word, Color Ink, Color Shadow)[] lines =
            [("VERTICAL", White, new("597897")), ("DISTRICT", Mint, new("25606c"))];
        float Width(string word, int atSize) => word.Sum(c => font.GetStringSize(c.ToString(), fontSize: atSize).X);
        float pitch = _brand.Size.Y / lines.Length;
        float widest = lines.Max(line => Width(line.Word, 100));
        int size = Mathf.FloorToInt(Math.Min(pitch * 1.1f, 100 * (_brand.Size.X - 14) / widest));
        float baseline = (pitch + font.GetAscent(size) - font.GetDescent(size)) / 2;
        foreach (var (word, color, shadow) in lines)
        {
            float tracking = (_brand.Size.X - Width(word, size)) / (word.Length - 1);
            float x = 0;
            foreach (char c in word)
            {
                string letter = c.ToString();
                Vector2 pos = new(Mathf.Round(x), Mathf.Round(baseline));
                _brand.DrawString(font, pos + new Vector2(0, 3), letter, fontSize: size, modulate: shadow);
                _brand.DrawString(font, pos, letter, fontSize: size, modulate: color);
                x += font.GetStringSize(letter, fontSize: size).X + tracking;
            }
            baseline += pitch;
        }
    }

    private void UpdateContinue()
    {
        var save = _listing?.Continue;
        var button = _buttons[0];
        button.Disabled = save == null;
        button.FocusMode = save == null ? FocusModeEnum.None : FocusModeEnum.All;
        button.MouseDefaultCursorShape = button.Disabled ? CursorShape.Arrow : CursorShape.PointingHand;
        _summary.Text = save == null
            ? _listing == null ? "Checking saves…" : _listing.Entries.Count > 0 ? "No usable saves" : "No saves yet"
            : $"{save.Name}  ·  {save.Location}  ·  {save.SavedUtc:g} UTC";
        DistrictHints.Set(button, save == null ? "" : _summary.Text + "\n" + save.Tower + "  ·  #" + save.Id[..8]);
        _warning.Text = _listing?.Warning ?? "";
        Arrange();
    }

    private void Arrange()
    {
        if (_home == null) return;
        if (Size.X < 1 || Size.Y < 1) return;
        bool shortMenu = Size.Y < 850 + (_textFactor - 1) * 144;
        bool narrow = Size.X < TextSize(1160);
        float left = Mathf.Round(Size.X * (narrow ? .05f : .077f));
        float width = Math.Min(Size.X - left * 2 - 24, Math.Max(488, TextSize(425)));
        float detailHeight = _buttons[0].Disabled ? 0 : TextSize(32);
        float stride = shortMenu ? TextSize(37) + 8 : 69;
        float warningHeight = _warning.Text.Length == 0 ? 0 : TextSize(27);
        float space = Size.Y - stride * _buttons.Length - detailHeight - warningHeight - 22;
        float brandScale = shortMenu ? Math.Clamp((space - 12) / 192, .29f, .85f) : 1;
        float top = shortMenu ? Mathf.Max(8, Mathf.Round((space - brandScale * 192) / 2)) : Mathf.Round((Size.Y - 940) / 2) + 92;
        _brand.Scale = Vector2.One * brandScale;
        _brand.Position = new(left, top);
        _brand.Size = new(488, 185);
        _brand.QueueRedraw();
        _tagline.AddThemeFontSizeOverride("font_size", FontSize(23));
        _tagline.Position = new(left, top + 201);
        _tagline.Visible = !shortMenu;
        _version.Visible = !shortMenu;
        _version.AddThemeFontSizeOverride("font_size", FontSize(17));
        if (_page == Page.Home)
        {
            _shade.Visible = narrow;
            _shade.Size = new(Math.Min(Size.X, left + width + 142), Size.Y);
        }
        _summary.AddThemeFontSizeOverride("font_size", FontSize(17));
        _warning.AddThemeFontSizeOverride("font_size", FontSize(17));
        float y = top + (shortMenu ? Mathf.Round(brandScale * 192) + 8 : 281);
        float rowHeight = stride - (shortMenu ? 3 : 8);
        for (int i = 0; i < _buttons.Length; i++)
        {
            var button = _buttons[i];
            button.AddThemeFontSizeOverride("font_size", FontSize(27));
            button.Position = new(left, y);
            button.Size = new(width, rowHeight);
            if (i == 0)
            {
                if (button.Disabled)
                {
                    _summary.AddThemeColorOverride("font_color", new Color("95a9c2"));
                    float indent = button.GetCombinedMinimumSize().X;
                    _summary.Position = new(left + indent, y + 1);
                    _summary.Size = new(width - indent, rowHeight);
                    _summary.VerticalAlignment = VerticalAlignment.Center;
                }
                else
                {
                    _summary.AddThemeColorOverride("font_color", Soft);
                    _summary.Position = new(left + 3, y + rowHeight + 1);
                    float summaryWidth = Math.Min(Size.X - left - 12, width + 56);
                    if (_listing?.Continue is { } record)
                    {
                        // Only the name may elide. Always leave room for the location and timestamp.
                        var suffix = $"{record.Location}  ·  {record.SavedUtc:g} UTC";
                        string tower = record.Name;
                        var font = _summary.GetThemeFont("font");
                        var runes = tower.EnumerateRunes().ToArray();
                        for (int n = runes.Length; n >= 0; n--)
                        {
                            _summary.Text = tower.Length > 0 ? tower + "  ·  " + suffix : suffix;
                            if (font.GetStringSize(_summary.Text, fontSize: FontSize(17)).X <= summaryWidth) break;
                            tower = n <= 1 ? "" : string.Concat(runes.Take(n - 1)) + "…";
                        }
                    }
                    _summary.Size = new(summaryWidth, TextSize(26));
                    y += TextSize(32);
                }
            }
            y += stride;
        }
        _version.Position = new(left, Size.Y - 48);
        _warning.Position = new(left, y);
        _warning.Size = new(Math.Min(Size.X - left - 12, width + 46), 0);
        _warning.MaxLinesVisible = shortMenu ? 1 : 2;
        _warning.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        DistrictHints.Set(_buttons[2], _warning.Text);
        if (_pageView != null)
        {
            var available = Size - new Vector2(left * 2, shortMenu ? 28 : 64);
            float h = Math.Min(available.Y, 826);
            _pageView.Position = new(left, Mathf.Round((Size.Y - h) / 2));
            _pageView.Size = new(Math.Min(Math.Max(TextSize(530), 566), available.X), h);
            _pageView.AddThemeConstantOverride("separation", shortMenu ? 8 : 20);
            if (_page == Page.Loading)
            {
                _pageView.GetChild<Label>(0).AddThemeFontSizeOverride("font_size", FontSize(28));
                _progress.AddThemeFontSizeOverride("font_size", FontSize(46));
            }
            else
            {
                _pageView.GetChild<Label>(0).AddThemeFontSizeOverride("font_size", FontSize(shortMenu ? 48 : 74));
                _formTheme.DefaultFontSize = FontSize(21);
                foreach (string type in new[] { "Label", "Button", "OptionButton", "LineEdit", "CheckButton" })
                    _formTheme.SetFontSize("font_size", type, FontSize(21));
            }
            _shade.Size = new(left + _pageView.Size.X + 94, Size.Y);
        }
    }

    // Small single-colour pixel pictograms. The button theme supplies the interaction tint.
    private static Texture2D MenuIcon(int index)
    {
        using var bitmap = Image.CreateEmpty(28, 28, false, Image.Format.Rgba8);
        bitmap.Fill(Colors.Transparent);
        void Rect(int x, int y, int w, int h, bool erase = false) =>
            bitmap.FillRect(new Rect2I(x * 2, y * 2, w * 2, h * 2), erase ? Colors.Transparent : Colors.White);
        switch (index)
        {
            case 0:
                for (int i = 0; i < 5; i++) Rect(3 + 2 * i, 2 + i, 2, 10 - 2 * i);
                break;
            case 1:
                Rect(6, 1, 2, 12); Rect(1, 6, 12, 2); break;
            case 2:
                Rect(0, 2, 6, 10); Rect(6, 4, 8, 8); Rect(1, 3, 4, 2, true);
                Rect(1, 5, 12, 6, true); Rect(1, 6, 12, 1); break;
            case 3:
                Rect(6, 0, 2, 14); Rect(0, 6, 14, 2); Rect(2, 4, 10, 6); Rect(4, 2, 6, 10);
                foreach (int i in new[] { 2, 10 }) foreach (int j in new[] { 2, 10 }) Rect(i, j, 2, 2);
                Rect(5, 5, 4, 4, true); break;
            case 4:
                Rect(4, 1, 5, 1); Rect(3, 2, 7, 4); Rect(4, 6, 5, 1);
                Rect(3, 8, 7, 1); Rect(2, 9, 9, 1); Rect(1, 10, 11, 3); break;
            case 5:
                Rect(6, 0, 2, 7);
                foreach (var x in new[] { 1, 11 }) Rect(x, 4, 2, 6);
                foreach (var x in new[] { 3, 9 }) { Rect(x, 2, 2, 2); Rect(x, 10, 2, 2); }
                Rect(5, 12, 4, 2); break;
        }
        return ImageTexture.CreateFromImage(bitmap);
    }
}
