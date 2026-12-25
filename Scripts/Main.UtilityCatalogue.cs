using Godot;
using System.IO;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Crew rooms use the dispatch system. They are a build group only, never a metered network.
    private static readonly string[] UtilityBuildGroups = [.. UtilityCatalog.Groups, "Operations"];
    private Button _favoriteCrewsOnly = null!;
    private static readonly string[] UtilitySystems = ["All", .. UtilityCatalog.Groups];
    private readonly Dictionary<string, Button> _utilityTabs = [];
    private VBoxContainer _utilityTabBar = null!;
    private string _utilityFilter = "all";
    private string _preferredUtilityFilter = "all";
    private string _preferredUtilityOverlay = "All";
    private string UtilityPrefsPath => Path.Combine(Path.GetDirectoryName(_favoriteHomesPath)!, "utility-filters.txt");

    // Remember explicit choices in the same profile as catalogue favorites.
    // Visiting a warning or using a search shortcut never changes these defaults.
    private void LoadUtilityFilters()
    {
        try
        {
            if (!File.Exists(UtilityPrefsPath)) return;
            var saved = File.ReadLines(UtilityPrefsPath).Take(2).ToArray();
            if (saved.Length != 2) return;
            if (saved[0] == "all" || UtilityBuildGroups.Any(name => name.ToLowerInvariant() == saved[0])) _preferredUtilityFilter = saved[0];
            if (UtilitySystems.Contains(saved[1])) _preferredUtilityOverlay = saved[1];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read utility filters. " + e.Message);
        }
    }

    private void SaveUtilityFilters()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(UtilityPrefsPath)!);
            File.WriteAllLines(UtilityPrefsPath, [_preferredUtilityFilter, _preferredUtilityOverlay]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to remember utility filters. " + e.Message);
        }
    }

    internal long? MovingUtility { get; private set; }

    // Hotel housekeeping also dispatches staff, but its cards belong to Hotel.
    private static string? UtilityGroup(string id) => id switch
    {
        "utility-room" => "Power",
        "public-restroom" => "Water",
        _ when ServiceCatalog.IsRoom(id) && ServiceCatalog.Find(id) is { IsOperations: true } => "Operations",
        _ => UtilityCatalog.Find(id)?.Group
    };

    private Control BuildUtilityTabs()
    {
        _utilityTabBar = BuildGroupFilters("Utility", UtilityBuildGroups, _utilityTabs, key =>
        {
            if (_utilityFilter != key && ActiveTool == "room") SetTool("select");
            _favoriteCrewsOnly.SetPressedNoSignal(false);
            _preferredUtilityFilter = _utilityFilter = key;
            SaveUtilityFilters();
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        }, out var grid, out _favoriteCrewsOnly);
        foreach (var (group, tab) in _utilityTabs)
        {
            tab.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            tab.AddThemeFontSizeOverride("font_size", 12);
            tab.AddThemeConstantOverride("line_spacing", 0);
            if (group is "maintenance" or "operations")
            {
                // Give the two longest labels their own rows.
                grid.RemoveChild(tab);
                _utilityTabBar.AddChild(tab);
            }
        }
        _utilityTabBar.MoveChild(_favoriteCrewsOnly, -1);
        return _utilityTabBar;
    }

    // The historical equipment labels contribute to the catalogue fingerprint in saves.
    private const string WorkshopId = "lift-machinery-room";
    private const string WorkshopTitle = "Lift Service Workshop";
    private static UtilityDefinition UtilityDisplayInfo(UtilityDefinition unit) => unit.Id == WorkshopId
        ? unit with
        {
            Name = WorkshopTitle,
            Role = "Optional. Lift machinery is included one floor above the top stop.",
            Connections = "At the top stop, leave one clear bay between the workshop and the bank."
        } : unit;

    private static FacilityDefinition UtilityDisplay(FacilityDefinition d) => d.Id == WorkshopId
        ? d with { Name = WorkshopTitle } : d;

    private IEnumerable<FacilityDefinition> FilterUtilities(IEnumerable<FacilityDefinition> matches)
    {
        var rooms = matches.Select(UtilityDisplay).ToArray();
        bool InGroup(FacilityDefinition d, string key) => key == "all" ||
            string.Equals(UtilityGroup(d.Id), key, StringComparison.OrdinalIgnoreCase);
        foreach (var (key, button) in _utilityTabs)
        {
            int count = rooms.Count(d => InGroup(d, key));
            HighlightSidebarTab(button, key == _utilityFilter);
            DistrictHints.Set(button, $"{button.AccessibilityName}  ·  {count} rooms");
        }
        _favoriteCrewsOnly.Visible = _utilityFilter == "operations";
        var filtered = rooms.Where(d => InGroup(d, _utilityFilter) &&
            (!_favoriteCrewsOnly.Visible || !_favoriteCrewsOnly.ButtonPressed || _favoriteServices.Contains(d.Id))).ToArray();
        _sidebarPaletteTitle.Text = $"UTILITIES  ·  {filtered.Length}";
        return filtered.OrderBy(d => UtilityCatalog.Find(d.Id) is { } unit ? unit.Starter ? 0 : 1 : 2);
    }

    private static string UtilityStaff(int count) => count == 0 ? "Automated" : $"{count} on duty";

    private static string UtilityTerms(UtilityDefinition unit) =>
        $"{unit.Group} {unit.Role} {unit.Capacity} {unit.Connections}" +
        (unit.Group == "Climate" ? " HVAC" : unit.Id == WorkshopId ? " " + WorkshopTitle + " optional" : "");

    private void UtilityCard(VBoxContainer card, FacilityDefinition d, BusinessRule rule)
    {
        void Line(string text, Color color, int size = 13)
        {
            var line = Wrap(text, size, color);
            line.AddThemeConstantOverride("line_spacing", 0);
            card.AddChild(line);
        }
        var unit = UtilityCatalog.Find(d.Id);
        Line($"{UtilityGroup(d.Id)}   ·   {d.Width} × {d.Height}", Accent, 14);
        Line($"{ExactMoney(d.CostMinor)}   ·   {ExactMoney(rule.UpkeepMinor)} / day", new Color("a5eac5"), 14);
        if (unit != null)
        {
            unit = UtilityDisplayInfo(unit);
            Line(unit.Capacity, Ink, 14);
            Line(unit.Role, Muted);
            Line(unit.Connections, Accent);
            Line($"{UtilityStaff(unit.Staff)}  ·  {unit.Draw} kW peak", Muted);
            Line($"Noise  ·  {unit.Noise}", Muted);
        }
        else
        {
            Line(d.Id switch
            {
                "utility-room" => $"Original plant  ·  {rule.Capacity} room slots",
                "public-restroom" => "Restroom for nearby cafés",
                _ => d.Description
            }, Ink);
            Line($"{UtilityStaff(rule.Staff)}  ·  Needs lobby access", Muted);
        }
    }

    private static string UtilityGuide(UtilityDefinition unit, string gate)
    {
        unit = UtilityDisplayInfo(unit);
        return $"{unit.Name}  ·  {unit.Group}\n{unit.Role}\n{unit.Capacity}\n\n" +
        $"PLACEMENT\n{unit.Width} × 1  ·  {ExactMoney(unit.CostMinor)}  ·  Rank {unit.Rank}\n" +
        (gate.Length == 0 ? "" : gate + "\n") + unit.Connections + "\n" +
        (unit.Roof ? "Keep the roof above this room clear. " : "") +
        "The preview shows expected service changes before you pay.\n\n" +
        $"OPERATION\n{UtilityStaff(unit.Staff)}  ·  Peak draw {unit.Draw} kW  ·  Noise {unit.Noise}\n" +
        $"Upkeep {ExactMoney(unit.UpkeepMinor)} / day before wages and supplies.\n" +
        "Use Building health for priority, repairs and shutdowns. Inspect a room to check local service.";
    }

    private void BeginUtilityMove(RoomInstance room)
    {
        if (IsPlanning) { SetStatus("Finish the blueprint before relocating equipment."); return; }
        SetTool("room", room.DefinitionId);
        MovingUtility = room.Id;
        _toolLabel.Text = "MOVE  /  " + UtilityDisplay(Catalog.Get(room.DefinitionId)).Name.ToUpperInvariant();
        SetStatus("Choose a clear destination. The existing room stays in place until you click. Escape cancels.");
    }

    private void PlaceUtility(int x, int floor)
    {
        var before = SimulationPaused ? Session.Serialize() : null;
        long? source = MovingUtility;
        var result = source is long id ? EditSession().MoveUtility(id, x, floor) : EditSession().BuildRoom(ActiveDefinition, x, floor);
        if (result.Success)
        {
            if (source.HasValue) SetTool("select");
            ClearEntitySelection();
            SelectedId = result.EntityId ?? source;
            _removedRoom = before == null ? null : (Session, Session.Tick, source, before, Session.Serialize(), true,
                source.HasValue ? "move" : "build");
            PlayCue(660);
        }
        Refresh();
        SetStatus(result.Message);
    }
}
