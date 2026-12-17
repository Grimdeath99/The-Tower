using Godot;
using System.IO;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Control _officeTabBar = null!;
    private GridContainer _officeGroups = null!;
    private readonly Dictionary<string, Button> _officeTabs = new();
    private string _officeFilter = "all";
    private readonly HashSet<string> _favoriteOffices = new(StringComparer.Ordinal);
    private Button _favoriteOfficesOnly = null!;
    private string _favoriteOfficesPath = "";
    private TextureRect _officeGuideArt = null!;

    // The card is illustrative. Only the placement ghost determines the built layout.
    private void AnimateBroadcastCard(TextureRect image, FacilityDefinition definition)
    {
        var timer = new Godot.Timer { WaitTime = 0.2, Autostart = true };
        int frame = 0;
        timer.Timeout += () =>
        {
            if (!image.IsVisibleInTree() || EnvironmentPreferences.ReducedMotion) return;
            frame = (frame + 1) % (20 * OfficeArt.BroadcastCount);
            image.Texture = OfficeArt.Preview(definition, frame, "busy", frame / 20);
        };
        image.AddChild(timer);
    }

    // Only the hovered card cycles. All ten stills use the same compact sheet.
    private void PreviewSuiteLayouts(Button card, TextureRect image, FacilityDefinition definition)
    {
        var timer = new Godot.Timer { WaitTime = 1.6 };
        int style = 0;
        void Reset()
        {
            timer.Stop();
            style = 0;
            image.Texture = OfficeArt.Preview(definition);
        }
        timer.Timeout += () =>
        {
            if (!image.IsVisibleInTree() || EnvironmentPreferences.ReducedMotion) { Reset(); return; }
            style = (style + 1) % OfficeArt.SuiteCount;
            image.Texture = OfficeArt.Preview(definition, style: style);
        };
        card.MouseEntered += () => { if (!EnvironmentPreferences.ReducedMotion) timer.Start(); };
        card.MouseExited += Reset;
        image.AddChild(timer);
    }

    // Keep the original small office on its own rules and save identity.
    private static bool IsOffice(FacilityDefinition d) => d.Operations.Model == "Office";
    private static string OfficeGroup(FacilityDefinition d) => d.Office?.Group ?? "Small";
    private static string? OfficeFilterKey(string text) => OfficeCatalog.Groups.Prepend("Small")
        .FirstOrDefault(name => name.Equals(text, StringComparison.OrdinalIgnoreCase))?.ToLowerInvariant();
    private static string OfficeSpan(int floor, int height) => height == 1 ? FloorName(floor)
        : $"{FloorName(floor)}–{FloorName(floor + height - 1)}";

    private void LoadOfficeFavorites()
    {
        _favoriteOfficesPath = Path.Combine(Path.GetDirectoryName(_favoriteHomesPath)!, "office-favorites.txt");
        _favoriteOffices.Clear();
        try
        {
            if (!File.Exists(_favoriteOfficesPath)) return;
            foreach (var key in File.ReadLines(_favoriteOfficesPath))
            {
                string? id = Catalog.TryGet(key, out _) ? key : OfficeCatalog.ResolvePackId(key);
                if (id != null && Catalog.TryGet(id, out var d) && d != null && IsOffice(d)) _favoriteOffices.Add(id);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read office favorites. " + e.Message);
        }
    }

    private Control BuildOfficeTabs()
    {
        _officeTabBar = BuildGroupFilters("Offices", OfficeCatalog.Groups.Prepend("Small"), _officeTabs, key =>
        {
            if (_officeFilter == key) return;
            if (ActiveTool == "room") SetTool("select");
            _officeFilter = key;
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        }, out _officeGroups, out _favoriteOfficesOnly);
        _browseCompanyNames = Button("Company names", () => OpenCompanyNames(),
            "Browse company names for every office or rename a tenant.");
        _browseCompanyNames.Name = "BrowseCompanyNames";
        _browseCompanyNames.Icon = HudIcon("office",16,Blue);
        _browseCompanyNames.FocusMode = FocusModeEnum.All;
        _browseCompanyNames.CustomMinimumSize = new(0,32);
        _browseCompanyNames.AddThemeFontSizeOverride("font_size",14);
        _browseCompanyNames.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _officeTabBar.AddChild(_browseCompanyNames);
        return _officeTabBar;
    }

    private IEnumerable<FacilityDefinition> FilterOffices(IEnumerable<FacilityDefinition> matches)
    {
        var rooms = matches.DistinctBy(d => d.Id).ToArray();
        static bool Match(FacilityDefinition d, string key) =>
            key == "all" || OfficeGroup(d).Equals(key, StringComparison.OrdinalIgnoreCase);
        foreach (var (key, tab) in _officeTabs)
        {
            int count = rooms.Count(d => Match(d, key));
            HighlightSidebarTab(tab, key == _officeFilter);
            if (key == "all") tab.Text = $"{tab.AccessibilityName}  {count}";
            DistrictHints.Set(tab, $"{tab.AccessibilityName}  ·  {count} offices");
        }
        var filtered = rooms.Where(d => Match(d, _officeFilter)).ToArray();
        _sidebarPaletteTitle.Text = $"OFFICES  ·  {filtered.Length}";
        return filtered.OrderBy(d => d.Office != null);
    }

    private static string OfficeTerms(FacilityDefinition d) =>
        $"Offices suite {OfficeGroup(d)} {d.Width} bays {d.Height} floors {d.Width}x{d.Height} " +
        (d.Office is { } v ? $"{v.PackId} {v.Description} {v.Capacity} staff {v.Hours} " +
            (v.WorkDays == 5 ? "weekdays" : "weekend Saturday") + (v.WorkDays == 7 ? " daily Sunday" : "") +
            (v.Group == "Headquarters" ? " HQ" : "") : "original compact");

    private static void OfficeCard(VBoxContainer body, FacilityDefinition d, BusinessRule rule)
    {
        string group = OfficeGroup(d) == "Headquarters" ? "HQ" : OfficeGroup(d);
        body.AddChild(Wrap($"{group}  ·  {rule.Capacity} staff", 14, Accent));
        body.AddChild(Wrap($"{d.Width} bays × {d.Height} {(d.Height == 1 ? "floor" : "floors")}", 14));
        body.AddChild(Wrap(d.Office?.Hours ?? $"{RoomHours(rule)}  ·  Daily", 14));
        body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}", 15, new Color("a5eac5")));
        body.AddChild(Wrap($"Ask {ExactMoney(rule.PriceMinor)} / day", 14));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)} / day", 13, Muted));
        if (d.Office is { } v) body.AddChild(Wrap($"{v.TermDays}d lease  ·  {v.SearchHours}h search", 13, Muted));
    }

    private string OfficeGuide(FacilityDefinition d, BusinessRule rule, string gate)
    {
        var v = d.Office;
        string where = v == null ? "Keep a route open to the ground lobby." :
            "Place the bottom-left bay. Connect every level to the lobby in both directions.";
        string terms = v == null ? $"The standard lease lasts {_rules.Management.LeaseDays} days." :
            $"{v.TermDays} days per lease  ·  {v.SearchHours} hours to find a tenant at the base rate before market effects.\n" +
            "A lower offer shortens the search. Changing the asking rent affects the next lease or renewal. " +
            "A signed lease pays through closed hours. Upkeep continues during vacancies.";
        return $"{d.Name}  ·  {OfficeGroup(d)}\n{v?.Description ?? d.Description}\n\n" +
            $"BUILD\n{ExactMoney(d.CostMinor)}  ·  {d.Width} bays × {d.Height} {(d.Height == 1 ? "floor" : "floors")}  ·  " +
            (gate.Length == 0 ? $"Rank {d.MinimumRank}" : gate) +
            $"\n{where} {RoomTransportHint}\n\nONE LEASE\n{rule.Capacity} positions  ·  {v?.Hours ?? RoomHours(rule) + " daily"}\n" +
            $"Daily asking rent {ExactMoney(rule.PriceMinor)}  ·  Upkeep {ExactMoney(rule.UpkeepMinor)}\n{terms}\n\n" +
            NeighborhoodGuidance(d.Id, rule.Model);
    }
}
