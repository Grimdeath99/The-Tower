using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private AcceptDialog _leisurePreviewDialog = null!;
    private readonly Dictionary<string, Button> _leisurePreviewTabs = new();
    private FacilityDefinition? _leisurePreviewDefinition;
    private Label _leisurePreviewTitle = null!, _leisurePreviewNote = null!, _leisurePreviewFacts = null!;
    private TextureRect _leisurePreviewPicture = null!;
    private double _cinemaPreviewSeconds;
    private int _cinemaPreviewFrame = -1;

    private HBoxContainer _filmBar = null!;
    private OptionButton _filmPicker = null!;
    private Control _filmSurface = null!;
    private int _previewFilm;
    private HBoxContainer _audienceBar = null!;
    private HSlider _audienceSlider = null!;
    private Label _audienceCount = null!;
    private string _previewState = "";

    private void BuildFilmPicker(VBoxContainer body)
    {
        _filmBar = Row(9);
        _filmBar.Visible = false;
        _filmBar.AddChild(Heading("Cinema", 27));
        var back = SidebarTab("Previous", () => SelectFilm(_previewFilm - 1));
        var next = SidebarTab("Next", () => SelectFilm(_previewFilm + 1));
        back.CustomMinimumSize = next.CustomMinimumSize = new Vector2(102, 38);
        back.SizeFlagsHorizontal = next.SizeFlagsHorizontal = SizeFlags.Fill;
        _filmPicker = new OptionButton
        {
            Name = "Films", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FitToLongestItem = false, ClipText = true, FocusMode = FocusModeEnum.All
        };
        for (int i = 0; i < CinemaFilms.Count; i++)
            _filmPicker.AddItem($"{i + 1:00} / {CinemaFilms.Count}   {CinemaFilms.Titles[i]}");
        _filmPicker.ItemSelected += i => SelectFilm((int)i);
        _filmBar.AddChild(back);
        _filmBar.AddChild(_filmPicker);
        _filmBar.AddChild(next);
        body.AddChild(_filmBar);
    }

    private void SelectFilm(int index)
    {
        _previewFilm = Mathf.PosMod(index, CinemaFilms.Count);
        _filmPicker.Select(_previewFilm);
        double attendance = _audienceSlider.Value;
        bool inShow = _filmSurface.Visible;
        PreviewLeisureState(_previewState == "some" ? "some" : "busy");
        if (inShow) _audienceSlider.Value = attendance;
    }

    private void DrawMovieSample()
    {
        if (!_filmSurface.Visible || _leisurePreviewPicture.Texture is not { } interior) return;
        var panel = _leisurePreviewPicture.Size;
        var size = interior.GetSize();
        float scale = Math.Min(panel.X / size.X, panel.Y / size.Y);
        Vector2 offset = (panel - size * scale) * .5f;
        var film = CinemaFilms.Frame(_previewFilm, _cinemaPreviewFrame);
        _filmSurface.DrawTextureRect(film, new Rect2(offset + CinemaFilms.Screen * scale, film.GetSize() * scale), false);
        CinemaAudience.Sample(_filmSurface, offset, scale, (int)_audienceSlider.Value,
            EnvironmentPreferences.ReducedMotion ? -1 : (int)(_cinemaPreviewSeconds * CinemaFilms.Fps));
    }

    private void BuildLeisurePreview()
    {
        _leisurePreviewDialog = Dialog("Leisure  ·  Activity preview", new Vector2I(768, 635), out var body);
        _leisurePreviewDialog.Name = "LeisurePreview";
        _leisurePreviewDialog.GetOkButton().Text = "Live";
        _leisurePreviewDialog.GetOkButton().TooltipText = "Return to the live tower and its previous speed.";
        _leisurePreviewTitle = Heading("", 30);
        _leisurePreviewTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(_leisurePreviewTitle);
        BuildFilmPicker(body);
        _leisurePreviewPicture = new TextureRect
        {
            Name = "Interior", TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            CustomMinimumSize = new Vector2(0, 288)
        };
        _filmSurface = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false,
            TextureFilter = TextureFilterEnum.Nearest };
        _leisurePreviewPicture.AddChild(_filmSurface);
        _filmSurface.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _filmSurface.Draw += DrawMovieSample;
        _leisurePreviewPicture.Resized += _filmSurface.QueueRedraw;
        body.AddChild(PropertyFrame(_leisurePreviewPicture, "071521", "41698a", 3, 10, 10));
        var tabs = new GridContainer { Columns = 3 };
        foreach (var (key, label) in new[]
        {
            ("construction", "Construction"), ("vacant", "Vacant"), ("closed", "Closed"),
            ("quiet", "Quiet"), ("some", "Some guests"), ("busy", "Busy")
        })
        {
            var tab = SidebarTab(label, () => PreviewLeisureState(key));
            tab.Name = key;
            tab.CustomMinimumSize = new(0, 34);
            _leisurePreviewTabs.Add(key, tab);
            tabs.AddChild(tab);
        }
        body.AddChild(tabs);
        _leisurePreviewNote = Wrap("", 16, Accent);
        _leisurePreviewFacts = Wrap("", 15, Ink);
        body.AddChild(_leisurePreviewNote);
        _audienceBar = Row(12);
        _audienceBar.Visible = false;
        _audienceCount = Heading("Audience", 17);
        _audienceCount.CustomMinimumSize = new Vector2(220, 25);
        _audienceBar.AddChild(_audienceCount);
        _audienceSlider = new HSlider { Name = "Audience", MinValue = 0, MaxValue = CinemaAudience.Capacity,
            Step = 1, SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.All };
        _audienceSlider.ValueChanged += amount =>
        {
            _audienceCount.Text = $"Audience   {(int)amount} / {CinemaAudience.Capacity}";
            _filmSurface.QueueRedraw();
        };
        _audienceBar.AddChild(_audienceSlider);
        body.AddChild(_audienceBar);
        body.AddChild(_leisurePreviewFacts);
        body.AddChild(Wrap("Clock paused  ·  Sample guests do not buy tickets. Choose Live to return to the tower.", 14, Muted));
    }

    private void OpenLeisurePreview(FacilityDefinition d)
    {
        if (d.Leisure is not { } v) return;
        _leisurePreviewDefinition = d;
        _leisurePreviewTitle.Text = $"{d.Name}  ·  {v.Group}";
        _leisurePreviewFacts.Text =
            $"{d.Description}\n{RoomHours(_rules.For(d.Id)!)}  ·  {v.Capacity} places  ·  {ExactMoney(v.PriceMinor)} base ticket  ·  {v.VisitMinutes} min + {v.ResetMinutes} min reset";
        bool cinema = d.Id == "multiplex-cinema";
        _filmBar.Visible = cinema;
        _leisurePreviewTitle.Visible = !cinema;
        if (cinema)
        {
            _previewFilm = 0;
            if (_propertyView?.Room is { DefinitionId: "multiplex-cinema" } room &&
                Session.LeisureFor(room.Id) is { } report)
                _previewFilm = report.Occupied > 0 ? CinemaFilms.Current(Session, room.Id)
                    : CinemaFilms.At(Session, room.Id, report.NextStartTick ?? Session.Tick);
            _filmPicker.Select(_previewFilm);
        }
        PreviewLeisureState(cinema ? "busy" : "quiet");
        _leisurePreviewDialog.PopupCentered();
        if (cinema) _filmPicker.GrabFocus(); else _leisurePreviewTabs["quiet"].GrabFocus();
    }

    private void PreviewLeisureState(string key)
    {
        if (_leisurePreviewDefinition is not { Leisure: not null } d) return;
        foreach (var (name, tab) in _leisurePreviewTabs) HighlightSidebarTab(tab, name == key);
        if (_leisurePreviewDialog.Visible) _leisurePreviewTabs[key].GrabFocus();
        bool cinemaClosing = d.Id == "multiplex-cinema" && key == "closed";
        bool cinemaBuilding = d.Id == "multiplex-cinema" && key == "construction";
        _previewState = key;
        _filmSurface.Visible = d.Id == "multiplex-cinema" && key is "busy" or "some";
        _audienceBar.Visible = _filmSurface.Visible;
        _leisurePreviewNote.Visible = !_filmSurface.Visible;
        if (_filmSurface.Visible) _audienceSlider.Value = key == "some" ? 58 : CinemaAudience.Capacity;
        _cinemaPreviewSeconds = 0;
        _cinemaPreviewFrame = cinemaBuilding ? LeisureArt.CinemaBuildFrame(0, !EnvironmentPreferences.ReducedMotion)
            : cinemaClosing ? (EnvironmentPreferences.ReducedMotion ? LeisureArt.CinemaDark : 0)
            : _filmSurface.Visible ? 0 : -1;
        _filmSurface.QueueRedraw();
        _leisurePreviewPicture.Texture = _filmSurface.Visible ? LeisureArt.Interior(d.Leisure!, 0, "some", 2)
            : LeisureArt.Preview(d, Math.Max(0, _cinemaPreviewFrame), key);
        _leisurePreviewNote.Text = key switch
        {
            "construction" when cinemaBuilding => EnvironmentPreferences.ReducedMotion
                ? "The auditorium is being fitted out. No admissions."
                : "Watch the auditorium take shape. Select Construction again to replay.",
            "construction" => "Work is in progress. No admissions.",
            "vacant" => "Unassigned shell preview. Owner-operated venues keep their furnishings between visits.",
            "closed" when cinemaClosing => EnvironmentPreferences.ReducedMotion
                ? "Curtains closed. Safety lights remain on."
                : "Curtains close and the house lights fade. Select Closed again to replay.",
            "closed" => "Shutters down outside opening hours or during a shutdown.",
            "quiet" => "Open and ready. No guests have entered yet.",
            "some" => "Light attendance. Guests hold individual places.",
            _ => "Busy. At least two thirds of the places are occupied."
        };
    }

    // The sample has its own clock. Advancing it must never move a real guest
    // or change the speed restored by Live, Escape or the window close button.
    private void AdvanceLeisurePreview(double delta)
    {
        if (_cinemaPreviewFrame < 0 || _leisurePreviewDefinition is not { } d) return;
        if (_filmSurface.Visible)
        {
            int phase = EnvironmentPreferences.ReducedMotion ? 0 : CinemaFilms.Phase(_cinemaPreviewSeconds += delta);
            if (phase == _cinemaPreviewFrame) return;
            _cinemaPreviewFrame = phase;
            _leisurePreviewPicture.Texture = LeisureArt.Interior(d.Leisure!, phase, "some", 2);
            _filmSurface.QueueRedraw();
            return;
        }
        _cinemaPreviewSeconds += delta;
        int frame = _previewState == "construction"
            ? LeisureArt.CinemaBuildFrame(_cinemaPreviewSeconds / LeisureArt.CinemaBuildPreviewSeconds, !EnvironmentPreferences.ReducedMotion)
            : EnvironmentPreferences.ReducedMotion ? LeisureArt.CinemaDark : LeisureArt.CinemaClosedFrame(_cinemaPreviewSeconds);
        if (frame == _cinemaPreviewFrame) return;
        _cinemaPreviewFrame = frame;
        _leisurePreviewPicture.Texture = LeisureArt.Preview(d, frame, _previewState);
    }
}
