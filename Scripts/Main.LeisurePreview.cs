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

    private void BuildLeisurePreview()
    {
        _leisurePreviewDialog = Dialog("Leisure  ·  Activity preview", new Vector2I(768, 635), out var body);
        _leisurePreviewDialog.Name = "LeisurePreview";
        _leisurePreviewDialog.GetOkButton().Text = "Live";
        _leisurePreviewDialog.GetOkButton().TooltipText = "Return to the live tower and its previous speed.";
        _leisurePreviewTitle = Heading("", 30);
        _leisurePreviewTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(_leisurePreviewTitle);
        _leisurePreviewPicture = new TextureRect
        {
            Name = "Interior", TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            CustomMinimumSize = new Vector2(0, 288)
        };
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
        PreviewLeisureState("quiet");
        _leisurePreviewDialog.PopupCentered();
        _leisurePreviewTabs["quiet"].GrabFocus();
    }

    private void PreviewLeisureState(string key)
    {
        if (_leisurePreviewDefinition is not { Leisure: not null } d) return;
        foreach (var (name, tab) in _leisurePreviewTabs) HighlightSidebarTab(tab, name == key);
        if (_leisurePreviewDialog.Visible) _leisurePreviewTabs[key].GrabFocus();
        _leisurePreviewPicture.Texture = LeisureArt.Preview(d, 0, key);
        _leisurePreviewNote.Text = key switch
        {
            "construction" => "Work is in progress. No admissions.",
            "vacant" => "Unassigned shell preview. Owner-operated venues keep their furnishings between visits.",
            "closed" => "Shutters down outside opening hours or during a shutdown.",
            "quiet" => "Open and ready. No guests have entered yet.",
            "some" => "Light attendance. Guests hold individual places.",
            _ => "Busy. At least two thirds of the places are occupied."
        };
    }
}
