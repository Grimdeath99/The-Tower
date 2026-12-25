using Godot;
using System.IO;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private VBoxContainer _leisureTabBar = null!;
    private GridContainer _leisureGroups = null!;
    private readonly Dictionary<string, Button> _leisureTabs = new();
    private string _leisureFilter = "all";
    private readonly HashSet<string> _favoriteLeisure = new(StringComparer.Ordinal);
    private Button _favoriteLeisureOnly = null!;
    private string _favoriteLeisurePath = "";

    // Classic venues keep their original, independently managed programmes.
    private static bool IsLeisure(FacilityDefinition d) => d.Local?.Role == "Leisure" || d.Leisure != null || d.Id is "cinema" or "event-hall";
    private string LeisureGroup(FacilityDefinition d) => d.Local != null ? CollectionFor(d.Local) : d.Leisure?.Group ?? "Classic";
    private static string? LeisureFilterKey(string category) =>
        category.Equals("Classic", StringComparison.OrdinalIgnoreCase) ? "classic" :
        LeisureCatalog.Groups.FirstOrDefault(g => g.Equals(category, StringComparison.OrdinalIgnoreCase))?.ToLowerInvariant();

    private void LoadLeisureFavorites()
    {
        _favoriteLeisurePath = Path.Combine(Path.GetDirectoryName(_favoriteHomesPath)!, "leisure-favorites.txt");
        _favoriteLeisure.Clear();
        try
        {
            if (!File.Exists(_favoriteLeisurePath)) return;
            foreach (var key in File.ReadLines(_favoriteLeisurePath))
            {
                string? id = Catalog.TryGet(key, out _) ? key : LeisureCatalog.ResolvePackId(key);
                if (id != null && Catalog.TryGet(id, out var d) && d != null && IsLeisure(d)) _favoriteLeisure.Add(id);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read leisure favorites. " + e.Message);
        }
    }

    private Control BuildLeisureTabs() => _leisureTabBar = BuildGroupFilters("Leisure",
        LeisureCatalog.Groups.Prepend("Classic").Append("Local").Append("Worldwide"), _leisureTabs, key =>
        {
            if (_leisureFilter == key) return;
            if (ActiveTool == "room") SetTool("select");
            _leisureFilter = key;
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        }, out _leisureGroups, out _favoriteLeisureOnly);

    private IEnumerable<FacilityDefinition> FilterLeisure(IEnumerable<FacilityDefinition> matches)
    {
        var venues = matches.DistinctBy(d => d.Id).ToArray();
        foreach (var (key, tab) in _leisureTabs)
        {
            int count = key == "all" ? venues.Length : venues.Count(d => LeisureGroup(d).Equals(key, StringComparison.OrdinalIgnoreCase));
            HighlightSidebarTab(tab, key == _leisureFilter);
            if (key == "all") tab.Text = $"{tab.AccessibilityName}  {count}";
            DistrictHints.Set(tab, key == "classic" ? "Screening Room and Event Hall" : $"{tab.AccessibilityName} · {count} venues");
        }
        var result = venues.Where(d => _leisureFilter == "all" || LeisureGroup(d).Equals(_leisureFilter, StringComparison.OrdinalIgnoreCase)).ToArray();
        _sidebarPaletteTitle.Text = $"LEISURE  ·  {result.Length}";
        // Show the new venues before Classic choices at the same rank.
        return result.OrderBy(d => d.Leisure == null);
    }

    // The same colours identify the four groups in the gallery and the directory.
    private static (string Icon, string Ink) LeisureMark(LeisureVenue v) => v.Group switch
    {
        "Fitness" => ("barbell", "7ee4bc"),
        "Games" => ("gamepad", "72c8fc"),
        "Attractions" => ("sky-wheel", "ffe09a"),
        _ => ("film", "ffa7bf")
    };

    private static string LeisureEntry(LeisureVenue v) =>
        !v.Scheduled ? "Walk-in" : v.MinimumGuests > 1 ? $"Session · {v.MinimumGuests}+" : "Session";

    private static string LeisureTerms(LeisureVenue v) =>
        $"{v.Group} {v.PackId} {v.Description} {LeisureEntry(v)} " +
        (v.Scheduled ? "scheduled tickets" : "individual tickets") + (v.Id switch
        {
            "multiplex-cinema" => " movies film screening",
            "cardio-club" => " gym treadmill exercise",
            "indoor-sky-wheel" => " ferris wheel ride",
            "planetarium" => " sky show stars",
            "observation-deck" => " lookout terrace view",
            _ => ""
        });

    private void LeisureCard(VBoxContainer body, FacilityDefinition d, LeisureVenue venue, BusinessRule rule)
    {
        body.AddChild(Wrap($"{venue.Group}  ·  {LeisureEntry(venue)}", 14, new Color(LeisureMark(venue).Ink)));
        body.AddChild(Wrap($"{RoomHours(rule)}  ·  {ExactMoney(rule.PriceMinor)} ticket", 13));
        body.AddChild(Wrap($"{rule.Capacity} guests  ·  {rule.Staff} staff", 14));
        body.AddChild(Wrap($"{venue.VisitMinutes} min + {venue.ResetMinutes} min reset", 13, Muted));
        body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}  ·  {d.Width} × {d.Height}", 14, new Color("a5eac5")));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)} / day", 13, Muted));
    }

    private static string FirstStart(LeisureVenue v, int offset)
    {
        int start = v.OpenHour * 60 + 15 + offset;
        return $"{start / 60:00}:{start % 60:00}";
    }

    private string LeisureGuide(LeisureVenue v, BusinessRule rule, string gate) =>
        $"{v.Name}  ·  {v.Group}\n{v.Description}\n\n" +
        $"BUILD\n{ExactMoney(v.CostMinor)}  ·  {v.Width} × {v.Height} bays/floors  ·  " +
        (gate.Length == 0 ? $"Rank {v.Rank}" : gate) +
        "\nKeep the bottom-left entrance connected to a lobby and allow space for the queue. " +
        RoomTransportHint + (v.Height > 1 ? " Guests still enter at the bottom." : "") +
        $"\n\nADMISSION\n{RoomHours(rule)}  ·  {LeisureEntry(v)}  ·  {v.Capacity} guests\n" +
        $"Ticket {ExactMoney(rule.PriceMinor)}  ·  {v.VisitMinutes} min activity  ·  {v.ResetMinutes} min reset\n" +
        (v.Scheduled
            ? $"First start {FirstStart(v, 0)}, then every {v.VisitMinutes + v.ResetMinutes} min. " +
              "Reservations open up to 30 minutes ahead. Only guests present at the start pay. " +
              (v.MinimumGuests > 1 ? $"At least {v.MinimumGuests} players must arrive. " : "") +
              "Stagger start times under Manage → Tickets to reduce elevator queues."
            : "Each station reopens after its own reset. Guests must have time to finish before closing.") +
        $"\n\nOPERATIONS\n{v.Staff} staff at {ExactMoney(rule.StaffSalaryMinor)} each per day. " +
        $"Upkeep {ExactMoney(rule.UpkeepMinor)} per day before wages. Keep utilities and a service route available.\n\n" +
        $"NEIGHBORHOOD\n{NeighborhoodGuidance(v.Id, rule.Model)}";
}
