using Godot;

namespace VerticalDistrict.Game;

public partial class TitleScreen
{
    private Control _home = null!, _brand = null!;
    private Label _tagline = null!, _version = null!, _summary = null!, _warning = null!;
    private readonly Button[] _buttons = new Button[6];
    private readonly string[] _captions = ["Continue", "New Game", "Load Game", "Settings", "Credits", "Quit"];
    private int TextSize(int size) => (int)Math.Round(size * _settings.TextSize / 15d);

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
        _brand = new Control { Name = "Wordmark", MouseFilter = MouseFilterEnum.Ignore };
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
        BgColor = new(fill), BorderColor = Mint, BorderWidthLeft = active ? 5 : 0,
        ContentMarginLeft = 24, ContentMarginRight = 42, ContentMarginTop = 0, ContentMarginBottom = 0
    };

    private void PaintBrand()
    {
        // Align the outside edges of both lines regardless of the different glyph widths.
        var font = Main.PixelHeading;
        foreach (var (word, y, color, shadow) in new[] {
                     ("VERTICAL", 82, White, new Color("597897")),
                     ("DISTRICT", 174, Mint, new Color("25606c")) })
        {
            const int size = 143;
            var letters = word.Select(c => c.ToString()).ToArray();
            float Width(string letter) => font.GetStringSize(letter, fontSize: size).X;
            float tracking = (_brand.Size.X - letters.Sum(Width)) / (letters.Length - 1);
            float x = 0;
            foreach (var letter in letters)
            {
                Vector2 pos = new(Mathf.Round(x), y);
                _brand.DrawString(font, pos + new Vector2(0, 5), letter, fontSize: size, modulate: shadow);
                _brand.DrawString(font, pos, letter, fontSize: size, modulate: color);
                x += Width(letter) + tracking;
            }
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
            : (save.TowerName == null ? "" : save.TowerName + "  ·  ") + $"{save.Location}  ·  {save.SavedAt:g}";
        DistrictHints.Set(button, save == null ? "" : _summary.Text + "\n" + save.FileName);
        _warning.Text = _listing?.Warning == null ? "" : save != null
            ? "Last save unavailable. Continue uses the latest valid save."
            : "Last save unavailable. Open Load Game for details.";
        Arrange();
    }

    private void Arrange()
    {
        if (_home == null) return;
        float left = Mathf.Round(Size.X * .077f);
        float top = Mathf.Round((Size.Y - 940) / 2) + 92;
        float width = Math.Max(488, TextSize(425));
        _brand.Position = new(left - 6, top);
        _brand.Size = new(494, 185);
        _brand.QueueRedraw();
        _tagline.AddThemeFontSizeOverride("font_size", TextSize(23));
        _tagline.Position = new(left, top + 201);
        _summary.AddThemeFontSizeOverride("font_size", TextSize(17));
        _warning.AddThemeFontSizeOverride("font_size", TextSize(17));
        float y = top + 281;
        for (int i = 0; i < _buttons.Length; i++)
        {
            var button = _buttons[i];
            button.AddThemeFontSizeOverride("font_size", TextSize(27));
            button.Position = new(left, y);
            button.Size = new(width, 61);
            if (i == 0)
            {
                if (button.Disabled)
                {
                    _summary.AddThemeColorOverride("font_color", new Color("95a9c2"));
                    float indent = 228 + (TextSize(27) - 27) * 5;
                    _summary.Position = new(left + indent, y + 1);
                    _summary.Size = new(width - indent, 61);
                    _summary.VerticalAlignment = VerticalAlignment.Center;
                }
                else
                {
                    _summary.AddThemeColorOverride("font_color", Soft);
                    _summary.Position = new(left + 3, y + 64);
                    if (_listing?.Continue is { } record)
                    {
                        // Only the name may elide. Always leave room for the location and timestamp.
                        var suffix = $"{record.Location}  ·  {record.SavedAt:g}";
                        string tower = record.TowerName ?? "";
                        var font = _summary.GetThemeFont("font");
                        var runes = tower.EnumerateRunes().ToArray();
                        for (int n = runes.Length; n >= 0; n--)
                        {
                            _summary.Text = tower.Length > 0 ? tower + "  ·  " + suffix : suffix;
                            if (font.GetStringSize(_summary.Text, fontSize: TextSize(17)).X <= width + 56) break;
                            tower = n <= 1 ? "" : string.Concat(runes.Take(n - 1)) + "…";
                        }
                    }
                    _summary.Size = new(width + 56, TextSize(26));
                    y += TextSize(32);
                }
            }
            y += 69;
        }
        _version.Position = new(left, Size.Y - 48);
        _warning.Position = new(left, y);
        _warning.Size = new(width + 46, 0);
        if (_pageView != null)
        {
            _pageView.Position = new(left, Mathf.Round((Size.Y - 826) / 2));
            _pageView.Size = new(Math.Clamp(TextSize(495), 566, 598), 826);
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
