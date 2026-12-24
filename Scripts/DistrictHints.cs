using Godot;

namespace VerticalDistrict.Game;

/// <summary>The root viewport caches its native tooltip delay at startup. Time the game's
/// own hints here so a new delay also works in a running tower and existing modal windows.</summary>
public partial class DistrictHints : CanvasLayer
{
    private const string HintKey = "district_hint";
    private Control? _tracked;
    private Label _hint = null!;
    private ulong _since;
    private Vector2 _anchor;

    internal static void Set(Control control, string text)
    {
        if (text.Length > 0) control.SetMeta(HintKey, text);
        else if (control.HasMeta(HintKey)) control.RemoveMeta(HintKey);
    }

    public override void _Ready()
    {
        Layer = 100;
        _hint = new Label { Name = "DistrictTip", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _hint.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new("061426"),
            BorderColor = new("83dcd4"), BorderWidthLeft = 3, ContentMarginLeft = 14, ContentMarginRight = 14,
            ContentMarginTop = 9, ContentMarginBottom = 9 });
        _hint.AddThemeColorOverride("font_color", Colors.White);
        AddChild(_hint);
    }

    public override void _Process(double delta)
    {
        var main = GetParent<Main>();
        var view = GetViewport();
        // Embedded dialogs are separate viewports and draw in front of every root canvas layer.
        if (main.HintDialog is { } modal)
            view = modal;
        var item = view.GuiGetHoveredControl();
        while (item != null && item is not TowerCanvas && !item.HasMeta(HintKey)) item = item.GetParent() as Control;
        if (item != null && (!item.IsVisibleInTree() || Input.GetMouseButtonMask() != 0 ||
            (main.SettingsActive && item.FindParent("SettingsScreen") == null))) item = null;
        var pointer = view.GetMousePosition();
        if (item != _tracked || pointer.DistanceSquaredTo(_anchor) > 25)
        {
            _tracked = item;
            _anchor = pointer;
            _since = Time.GetTicksMsec();
            _hint.Hide();
        }
        if (item == null || Time.GetTicksMsec() - _since < main.Preferences.TooltipDelay * 1000) return;
        if (_hint.GetViewport() != view) _hint.Reparent(view == GetViewport() ? this : view, false);
        // Resolve the cell after the delay so a moving camera, a paused edit or
        // a demolition under a stationary pointer cannot leave a stale label.
        var message = item is TowerCanvas canvas ? main.RoomHint(canvas.GetLocalMousePosition()) : item.GetMeta(HintKey).AsString();
        if (message.Length == 0) { _hint.Hide(); return; }
        float factor = view == GetViewport() ? main.UiScale : 1;
        int fontSize = Mathf.RoundToInt(main.UiTextFactor * 15);
        if (_hint.Visible && _hint.Text == message && _hint.Scale.X == factor && _hint.GetThemeFontSize("font_size") == fontSize) return;
        _hint.Scale = Vector2.One * factor;
        _hint.Theme = main.Theme;
        _hint.AddThemeFontSizeOverride("font_size", fontSize);
        _hint.Text = message;
        var size = view.GetVisibleRect().Size;
        float width = Math.Min(Math.Min(520, (size.X - 24) / factor), 42 + main.Theme.DefaultFont.GetStringSize(message, fontSize: fontSize).X);
        _hint.Size = new(width, 0);
        _hint.Position = new(Math.Clamp(pointer.X + 12, 4, Math.Max(4,size.X - width * factor - 8)),
            pointer.Y + _hint.Size.Y * factor + 32 > size.Y ? Math.Max(4,pointer.Y - _hint.Size.Y * factor - 12) : pointer.Y + 24);
        _hint.Show();
    }
}
