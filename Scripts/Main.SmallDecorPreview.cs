using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private AcceptDialog _smallPreview = null!;
    private TextureRect _smallPicture = null!;
    private Label _smallTitle = null!, _smallFacts = null!, _smallCaption = null!, _smallFrameNumber = null!;
    private Button _smallPlayback = null!, _smallStep = null!, _copyDecor = null!;
    private Control _decorActions = null!;
    private readonly Dictionary<string, Button> _smallStates = new();
    private DecorDesign? _smallDesign;
    private string _smallState = "quiet";
    private int _smallFrame;
    private double _smallElapsed;
    private bool _smallPlaying = true;

    private static string DecorCapacityText(DecorDesign design) =>
        (design.Capacity == 1 ? "1 visitor" : $"{design.Capacity} visitors") + "  ·  " +
        (design.Seats == 1 ? "1 seat" : $"{design.Seats} seats");

    private void BuildDecorActions(VBoxContainer body)
    {
        _decorActions = Row(6);
        _decorActions.Visible = false;
        var preview = PropertyButton("Preview activity", "film", () =>
        {
            if (_propertyView?.Room is { } room) OpenSmallDecorPreview(DecorCatalog.Get(room.DefinitionId));
        });
        _copyDecor = PropertyButton("Copy room", "cube", () =>
        {
            if (_propertyView?.Room is not { } room) return;
            FocusBuildEntry("Decor", room.DefinitionId);
            if (World.Rank >= DecorCatalog.Get(room.DefinitionId).Rank) SetTool("room", room.DefinitionId);
        });
        foreach (var button in new[] { preview, _copyDecor })
        {
            button.FocusMode = FocusModeEnum.All;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _decorActions.AddChild(button);
        }
        body.AddChild(_decorActions);
    }

    private void BuildSmallDecorPreview()
    {
        _smallPreview = Dialog("Decor  ·  Activity preview", new Vector2I(676, 568), out var body);
        _smallPreview.Name = "SmallDecorPreview";
        _smallPreview.GetOkButton().Text = "Back to tower";
        body.AddThemeConstantOverride("separation", 9);
        body.AddChild(_smallTitle = Heading("", 30));
        _smallFacts = Wrap("", 16, Accent);
        body.AddChild(_smallFacts);
        _smallPicture = new TextureRect
        {
            Name = "Interior", TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            CustomMinimumSize = new Vector2(0, 240)
        };
        body.AddChild(PropertyFrame(_smallPicture, "071521", "41698a", 3, 10, 10));
        var tabs = Row(3);
        foreach (var (key, label) in new[]
        {
            ("quiet", "Quiet"), ("some", "Some people"), ("busy", "Busy"),
            ("closed", "Closed"), ("construction", "Construction")
        })
        {
            var tab = SidebarTab(label, () => SetSmallDecorState(key));
            tab.Name = key;
            tab.CustomMinimumSize = new(0, 38);
            tab.AddThemeFontSizeOverride("font_size", 14);
            tab.ClipText = true;
            tab.TooltipText = label;
            _smallStates.Add(key, tab);
            tabs.AddChild(tab);
        }
        body.AddChild(tabs);
        body.AddChild(_smallCaption = Wrap("", 15, Ink));
        var playback = Row(8);
        _smallPlayback = Button("Pause", () =>
        {
            _smallPlaying = !_smallPlaying;
            _smallElapsed = 0;
            RefreshSmallDecorFrame();
        });
        _smallStep = Button("Next frame", () =>
        {
            _smallPlaying = false;
            _smallElapsed = 0;
            _smallFrame = (_smallFrame + 1) % 4;
            RefreshSmallDecorFrame();
        });
        foreach (var button in new[] { _smallPlayback, _smallStep })
        {
            button.FocusMode = FocusModeEnum.All;
            button.CustomMinimumSize = new(128, 36);
            playback.AddChild(button);
        }
        playback.AddChild(Space());
        playback.AddChild(_smallFrameNumber = Text("", 15, Accent));
        body.AddChild(playback);
        body.AddChild(Wrap("Tower paused. Sample visitors only. Seats count toward visitor capacity.", 14, Muted));
    }

    private void OpenSmallDecorPreview(DecorDesign design)
    {
        _smallDesign = design;
        _smallTitle.Text = $"{design.Name}   ·   {design.Width} × 1";
        _smallFacts.Text = $"{DecorCapacityText(design)}   ·   Rank {design.Rank}   ·   {ExactMoney(design.CostMinor)}   ·   {ExactMoney(design.UpkeepMinor)} / day";
        SetSmallDecorState(_smallState);
        _smallPreview.PopupCentered();
        _smallStates[_smallState].GrabFocus();
    }

    private void SetSmallDecorState(string state)
    {
        if (_smallDesign is not { } d) return;
        if (_smallState != state) { _smallFrame = 0; _smallElapsed = 0; }
        _smallState = state;
        foreach (var (key, tab) in _smallStates) HighlightSidebarTab(tab, key == state);
        _smallCaption.Text = state switch
        {
            "construction" => d.Width == 1 ? "One worker installs the fixtures. Visits start when work finishes."
                : "Two workers install the fixtures. Visits start when work finishes.",
            "closed" => "Lights off and shutters locked. No visitors can enter.",
            "some" => $"Visitors  1 / {d.Capacity}  ·  " + (d.Seats == 0 ? "Standing at the display." : "One seat in use."),
            "busy" => $"Visitors  {d.Capacity} / {d.Capacity}  ·  {d.Seats} seated  ·  {d.Capacity - d.Seats} standing",
            _ => d.Description
        };
        RefreshSmallDecorFrame();
    }

    private void RefreshSmallDecorFrame()
    {
        if (_smallDesign is not { } d) return;
        _smallPicture.Texture = DecorArt.Preview(d.Id, _smallState, _smallFrame);
        _smallStep.Disabled = _smallState == "closed";
        _smallFrameNumber.Text = _smallStep.Disabled ? "Unlit" : $"Frame {_smallFrame + 1} / 4";
        _smallPlayback.Disabled = _smallStep.Disabled || EnvironmentPreferences.ReducedMotion;
        _smallPlayback.Text = _smallPlayback.Disabled ? "Still" : _smallPlaying ? "Pause" : "Play";
    }

    // Only the sample frame advances. Closing the window releases the clock
    // without modifying the current speed, seat reservations or undo history.
    private void AdvanceSmallDecorPreview(double delta)
    {
        if (!_smallPlaying || _smallState == "closed" || _smallDesign is not { } d || EnvironmentPreferences.ReducedMotion) return;
        _smallElapsed += delta * d.Fps;
        if (_smallElapsed < 1) return;
        int steps = (int)_smallElapsed;
        _smallElapsed -= steps;
        _smallFrame = (_smallFrame + steps) % 4;
        RefreshSmallDecorFrame();
    }
}
