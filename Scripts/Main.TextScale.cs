using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Keep the 15-unit design grid for layout and legacy preferences. Scale
    // only glyphs and round once, after applying the player's percentage.
    private const int DesignTextSize = 15;
    internal static int FontPixels(int designSize, double scale = 1) =>
        Math.Max(1, (int)Math.Round(designSize * 14d * scale / DesignTextSize, MidpointRounding.AwayFromZero));

    private const string OriginalFontSize = "district_original_font_size";
    private const string OriginalDialogSize = "district_original_dialog_size";
    private const string OriginalDialogMinimum = "district_original_dialog_minimum";
    private int _interfaceTextSize = DesignTextSize;
    private SceneTree? _textScaleTree;

    private float _textFactor = 1;
    private static readonly string[] TextOverrides = ["font_size", "normal_font_size", "bold_font_size",
        "italics_font_size", "bold_italics_font_size", "mono_font_size", "title_font_size"];

    private void InitializeInterfaceTextScaling()
    {
        ApplyInterfaceTextSize(ScaledBaseSize());
        Callable.From(ResizeInterface).CallDeferred();
    }

    private void ApplyInterfaceTextSize(int size)
    {
        // Keep exact 10% increments even when the 15-unit base rounds to a half pixel.
        _textFactor = size == ScaledBaseSize() ? UiTextFactor : size / (float)DesignTextSize;
        _interfaceTextSize = size;
        int fontSize = FontPixels(DesignTextSize, TextScale);
        Theme.DefaultFontSize = fontSize;
        foreach (var type in new[] { "Label", "Button", "LineEdit", "TextEdit", "CodeEdit", "OptionButton",
                     "CheckBox", "CheckButton", "LinkButton", "PopupMenu", "ItemList", "Tree", "TooltipLabel" })
            Theme.SetFontSize("font_size", type, fontSize);
        foreach (var key in TextOverrides[1..^1]) Theme.SetFontSize(key, "RichTextLabel", fontSize);
        Theme.SetFontSize("title_font_size", "Window", fontSize);
        foreach (var child in GetChildren()) ScaleInterfaceBranch(child);
        if (_uiRoot == null) return;
        _diningTabBar.Vertical = size > DesignTextSize;
        _serviceGroups.Columns = _leisureGroups.Columns = size > 16 ? 1 : 2;
        _officeGroups.Columns = size > DesignTextSize ? 1 : 2;
        FitHudText();
        _roomFinder.PlaceholderText = size > 17 ? "Find a room…" : "Search rooms, tenants…";
        _propertyPhoto.CustomMinimumSize = new Vector2(0, size > 17 ? 118 : 128);
    }

    private static bool IndependentSizing(Node node) => node is TitleScreen or SettingsControls or CanvasLayer
        or TowerCanvas or SubViewport || node.Name == "WorldStage";

    private void ScaleAddedInterfaceNode(Node node)
    {
        if (node is not (Control or Window)) return;
        for (Node? ancestor = node; ancestor != this; ancestor = ancestor.GetParent())
            if (ancestor == null || IndependentSizing(ancestor)) return;
        if (node is Window window)
        {
            if (window is PopupMenu)
            {
                window.ContentScaleFactor = UiScale;
                window.AboutToPopup += () => window.ContentScaleFactor = window.GetParent().GetViewport() == GetWindow() ? UiScale : 1;
                return;
            }
            if (!window.HasMeta(OriginalDialogSize))
            {
                window.SetMeta(OriginalDialogSize, window.Size);
                window.SetMeta(OriginalDialogMinimum, window.MinSize);
                window.VisibilityChanged += () =>
                {
                    if (window.Visible && window.IsInsideTree()) FitInterfaceWindow(window);
                };
            }
            if (window is AcceptDialog && window.Theme == null) window.Theme = Theme;
        }
        else ApplyFontOverrides((Control)node);
    }

    private void ApplyFontOverrides(Control control)
    {
        foreach (string key in TextOverrides)
        {
            if (!control.HasThemeFontSizeOverride(key)) continue;
            var meta = key == "font_size" ? OriginalFontSize : OriginalFontSize + "_" + key;
            if (!control.HasMeta(meta)) control.SetMeta(meta, control.GetThemeFontSize(key));
            int scaled = FontPixels(control.GetMeta(meta).AsInt32(), TextScale);
            if (control.GetThemeFontSize(key) != scaled) control.AddThemeFontSizeOverride(key, scaled);
        }
        if (control is Label { LabelSettings: { } settings } label)
        {
            const string original = "district_source_label_size";
            if (!label.HasMeta(original))
            {
                label.SetMeta(original, settings.FontSize);
                label.LabelSettings = (LabelSettings)settings.Duplicate();
            }
            label.LabelSettings.FontSize = FontPixels(label.GetMeta(original).AsInt32(), TextScale);
        }
    }

    private void ScaleInterfaceBranch(Node node)
    {
        if (IndependentSizing(node)) return;
        if (node is Control control) ApplyFontOverrides(control);
        if (node is PopupMenu popup) popup.ContentScaleFactor = popup.GetParent().GetViewport() == GetWindow() ? UiScale : 1;
        foreach (var child in node.GetChildren(includeInternal: true)) ScaleInterfaceBranch(child);
    }

    private double TextScale => _textFactor == UiTextFactor ? _previewSizing.Text / 100d : _textFactor;

    private int ScaledTextSize(int original) => Math.Max(1,
        (int)Math.Round(original * TextScale, MidpointRounding.AwayFromZero));

    // Embedded windows are sibling viewports. Each gets the scale once, including
    // popups opened from the save browser. Window size also reserves space for its title.
    private void FitInterfaceWindow(Window window)
    {
        if (window is PopupMenu || !window.HasMeta(OriginalDialogSize)) return;
        var viewport = window.GetParent().GetViewport().GetVisibleRect().Size;
        bool nested = window.GetParent().GetViewport() is Window parent && parent != GetWindow();
        float factor = nested ? 1 : UiScale;
        var original = window.GetMeta(OriginalDialogSize).AsVector2I();
        var minimum = window.GetMeta(OriginalDialogMinimum).AsVector2I();
        if (window == _browser) original = new(1140, 800);
        if (window is FileDialog) original = new(880, 610);
        bool adaptive = window == _browser || window == _prestige;
        Vector2 available = (viewport - (window.Borderless ? new Vector2(16, 16) : new Vector2(22, 68))).Max(Vector2.One);
        var target = ((Vector2)original.Max(minimum) * (adaptive ? 1 : Math.Min(1.3f, _textFactor))).Min(available / factor);
        if (window is FileDialog) factor = Math.Min(factor, Math.Min(available.X / 740, available.Y / 520));
        window.ContentScaleFactor = factor;
        var desired = (Vector2I)(target * factor).Ceil();
        var cap = (Vector2I)available;
        window.MinSize = ((Vector2I)((Vector2)minimum * factor).Ceil()).Min(cap);
        window.Size = desired.Max(window.MinSize).Min(cap);
        window.Position = (Vector2I)((viewport - window.Size) * .5f).Round();
        if (window == _browser) _browser.FitControls(target, UiTextFactor);
        if (window == _prestige) FitPrestigeContent(target.X);
        if (window == _activityWindow) FitTowerActivity();
        // Rows can receive their overrides after entering the tree.
        ScaleInterfaceBranch(window);
        var focus = window.GuiGetFocusOwner();
        if (focus != null)
            Callable.From(() => RevealFocus(focus)).CallDeferred();
        foreach (var child in window.GetChildren().OfType<Window>().Where(w => w.Visible)) FitInterfaceWindow(child);
    }

    private static void RevealFocus(Control control)
    {
        if (!IsInstanceValid(control) || !control.IsVisibleInTree()) return;
        for (var node = control.GetParent(); node is Control; node = node.GetParent())
            if (node is ScrollContainer scroll) scroll.EnsureControlVisible(control);
    }

    /// <summary>Viewport smoke helper: explicit labels, heading hierarchy, and new controls.</summary>
    private void VerifyInterfaceTextScaling()
    {
        var previous = _interfaceTextSize;
        ApplyInterfaceTextSize(20);
        if (Theme.DefaultFontSize != 19 || _funds.GetThemeFontSize("font_size") != 31
            || _summary.GetThemeFontSize("font_size") != 17)
            throw new InvalidOperationException("Text scaling did not resize existing overrides and preserve heading hierarchy.");
        var dynamicLabel = Text("Dynamic text scaling check", 14);
        _facilityBody.AddChild(dynamicLabel);
        if (dynamicLabel.GetThemeFontSize("font_size") != 17)
            throw new InvalidOperationException("Dynamically created interface text did not inherit the selected scale.");
        ApplyInterfaceTextSize(14);
        if (dynamicLabel.GetThemeFontSize("font_size") != 12 || _funds.GetThemeFontSize("font_size") != 22)
            throw new InvalidOperationException("Text scaling compounded rounding instead of preserving original sizes.");
        _facilityBody.RemoveChild(dynamicLabel);
        dynamicLabel.QueueFree();
        ApplyInterfaceTextSize(previous);
    }

    public override void _ExitTree()
    {
        GetWindow().FilesDropped -= OnSaveFilesDropped;
        GetViewport().SizeChanged -= ResizeInterface;
        _simulation?.Dispose();
        ShutdownFloorReports();
        _saves?.Shutdown();
        _workers?.Dispose();
        if (_preferences != null) _preferences.Changed -= PreferencesCommitted;
        if (_textScaleTree != null && GodotObject.IsInstanceValid(_textScaleTree))
            _textScaleTree.NodeAdded -= ScaleAddedInterfaceNode;
    }
}
