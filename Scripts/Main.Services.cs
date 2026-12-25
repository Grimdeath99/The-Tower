using Godot;
using System.IO;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly string[] PublicServiceGroups = ServiceCatalog.Groups.Where(g => g != "Operations").ToArray();
    private Control _serviceTabBar = null!;
    private GridContainer _serviceGroups = null!;
    private readonly Dictionary<string, Button> _serviceTabs = new();
    private string _serviceFilter = "all";
    private readonly HashSet<string> _favoriteServices = new(StringComparer.Ordinal);
    private Button _favoriteServicesOnly = null!;
    private string _favoriteServicesPath = "";

    // The existing restroom is a passive amenity. It stays in the catalogue,
    // but does not create appointments or a second set of fees.
    private static bool IsServiceRoom(FacilityDefinition d) => d.Local?.Role == "Service" || d.Service != null || d.Id == "public-restroom";
    private string ServiceGroup(FacilityDefinition d) => d.Local != null ? CollectionFor(d.Local) : d.Service?.Group ?? "Convenience";
    private static string? ServiceFilterKey(string category) =>
        PublicServiceGroups.FirstOrDefault(g => g.Equals(category, StringComparison.OrdinalIgnoreCase))?.ToLowerInvariant();

    private void LoadServiceFavorites()
    {
        _favoriteServicesPath = Path.Combine(Path.GetDirectoryName(_favoriteHomesPath)!, "service-favorites.txt");
        _favoriteServices.Clear();
        try
        {
            if (!File.Exists(_favoriteServicesPath)) return;
            foreach (var key in File.ReadLines(_favoriteServicesPath))
            {
                string? id = Catalog.TryGet(key, out _) ? key : ServiceCatalog.ResolvePackId(key);
                if (id != null && Catalog.TryGet(id, out var d) && d != null && IsServiceRoom(d)) _favoriteServices.Add(id);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read service favorites. " + e.Message);
        }
    }

    private Control BuildServiceTabs()
    {
        _serviceTabBar = BuildGroupFilters("Services", PublicServiceGroups.Append("Local").Append("Worldwide"), _serviceTabs, key =>
        {
            if (_serviceFilter == key) return;
            if (ActiveTool == "room") SetTool("select");
            _serviceFilter = key;
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        }, out _serviceGroups, out _favoriteServicesOnly);
        _favoriteServicesOnly.Text = "Favorites";
        _favoriteServicesOnly.AccessibilityName = "Favorites only";
        _favoriteServicesOnly.AddThemeFontSizeOverride("font_size", 13);
        return _serviceTabBar;
    }

    private IEnumerable<FacilityDefinition> FilterServices(IEnumerable<FacilityDefinition> matches)
    {
        var rooms = matches.DistinctBy(d => d.Id).ToArray();
        foreach (var (key, tab) in _serviceTabs)
        {
            int count = key == "all" ? rooms.Length : rooms.Count(d => ServiceGroup(d).Equals(key, StringComparison.OrdinalIgnoreCase));
            HighlightSidebarTab(tab, key == _serviceFilter);
            if (key == "all") tab.Text = $"{tab.AccessibilityName}  {count}";
            DistrictHints.Set(tab, $"{tab.AccessibilityName}  ·  {count} rooms");
        }
        var result = rooms.Where(d => _serviceFilter == "all" || ServiceGroup(d).Equals(_serviceFilter, StringComparison.OrdinalIgnoreCase)).ToArray();
        _sidebarPaletteTitle.Text = $"SERVICES  ·  {result.Length}";
        return result.OrderBy(d => d.Service == null);
    }

    private static (string Icon, string Ink) ServiceMark(ServiceDefinition v) => v.Group switch
    {
        "Healthcare" => ("clinic", "7ee4bc"),
        "Education" => ("book", "c4aeff"),
        "Convenience" => ("parcel", "ffe09a"),
        _ => ("wrench", "72c8fc")
    };

    private static string ServiceTerms(ServiceDefinition d) =>
        $"{(d.IsOperations ? "Utilities crews" : "Services")} {d.Name} {d.PackId} {d.Group} {d.Description} " + (d.FeeMinor == 0 ? "free " : "") + (d.Id switch
        {
            "medical-center" => "hospital clinic first aid",
            "parcel-lockers" => "mail packages self service",
            "daycare" => "childcare nursery",
            "service-room" => "cleaning common cleaner",
            "maintenance-shop" => "repair workshop",
            "tower-service-center" => "maintenance cleaning assistance",
            "security-room" => "lost property assistance",
            _ => ""
        });

    private static string ServiceHours(int open, int close) =>
        open == 0 && close == 24 ? "24 hours" : $"{open:00}:00–{close:00}:00";

    private static string ServiceFee(ServiceDefinition d, long fee) =>
        d.Id == "medical-center" ? $"{ExactMoney(fee)} clinic · First aid free" :
        d.IsOperations ? "No fee" : fee == 0 ? "Free" : $"{ExactMoney(fee)} per visit";

    private static string ServiceTradeoff(ServiceDefinition d) => d.IsOperations
        ? "Shorter dispatch trips nearby. Crews share lifts and cost wages."
        : $"Shorter trips nearby. Allow space for {d.QueueLimit} waiting.";

    private void ServiceCard(VBoxContainer body, FacilityDefinition d, BusinessRule rule)
    {
        if (d.Service is { } v)
        {
            var mark = ServiceMark(v);
            var heading = Row(5);
            heading.MouseFilter = MouseFilterEnum.Ignore;
            heading.AddChild(Glyph(mark.Icon, 16, mark.Ink));
            heading.AddChild(Text(v.Group, 14, new Color(mark.Ink)));
            body.AddChild(heading);
            body.AddChild(Wrap($"{ServiceHours(v.OpenHour, v.CloseHour)}  ·  {v.VisitMinutes} min", 14));
            body.AddChild(Wrap($"{v.Capacity} {(v.IsOperations ? "jobs" : "places")}  ·  Queue {v.QueueLimit}", 14));
            body.AddChild(Wrap(v.InitialStaff == v.Staff ? $"{v.Staff} staff  ·  {ServiceFee(v, v.FeeMinor)}"
                : $"{v.InitialStaff} of {v.Staff} staff  ·  No fee", 13, Muted));
        }
        else
        {
            body.AddChild(Wrap("Convenience  ·  Free", 14, new Color("ffe09a")));
            body.AddChild(Wrap("24 hours  ·  No staff", 14));
            body.AddChild(Wrap("Supports nearby dining. No appointments.", 13, Muted));
        }
        body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}  ·  {d.Width} × {d.Height}", 14, new Color("a5eac5")));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)} / day", 13, Muted));
    }

    private static string ServiceGuide(ServiceDefinition v, BusinessRule rule, string gate) =>
        $"{v.Name}  ·  {v.Group}\n{v.Description}\n{ServiceTradeoff(v)}\n\n" +
        $"BUILD\n{ExactMoney(v.CostMinor)}  ·  {v.Width} bays × {v.Height} floors  ·  " +
        (gate.Length == 0 ? $"Rank {v.Rank}" : gate) +
        "\nPlace the bottom-left entrance on a route to the lobby. " + RoomTransportHint +
        $"\n\n{ServiceHours(v.OpenHour, v.CloseHour)}  ·  {ServiceFee(v, v.FeeMinor)}\n" +
        $"{v.VisitMinutes} min per request  ·  {v.Capacity} active  ·  {v.QueueLimit} waiting\n" +
        (v.IsOperations ? "Work orders earn no visitor fees." : "Visits must finish by closing. Fees post on completion.") +
        $"\n\nDAILY COSTS\nFixed upkeep {ExactMoney(v.UpkeepMinor)} before wages and utilities.\n" +
        (v.Staff == 0 ? "Self-service. No wages." :
         $"{v.Staff} staff for full capacity at {ExactMoney(rule.StaffSalaryMinor)} per worker per day.") +
        (v.InitialStaff == v.Staff ? "" : $" Starts with {v.InitialStaff} worker.") +
        "\nChange hours and staffing in Manage → Operations.";

    private string ServiceAccessPreview(ServiceDefinition d, int x, int floor)
    {
        var game = BuildingSession;
        var lobby = game.World.Rooms.FirstOrDefault(r => r.DefinitionId == "lobby" && r.Floor == 0 && game.OperationFor(r.Id)?.Open == true);
        if (lobby == null) return GameSession.LobbyRequired;
        var activity = d.IsOperations ? TransportActivity.StaffCommute : TransportActivity.Public;
        var landing = game.Transport.NearestArrival(0, lobby.X, floor, x, activity);
        if (landing == null && (floor != 0 || !game.Transport.CanReach(0, lobby.X, floor, x, activity)))
            return game.Transport.DiagnoseRoute(0, lobby.X, floor, x, activity).Reason;
        string link = landing == null ? "Lobby" : landing.Kind == RouteKind.Elevator ? $"Elevator {landing.BankId}" :
            game.Transport.Stairs.Any(s => s.X == landing.ToX && s.LowerFloor == Math.Min(landing.FromFloor, landing.ToFloor)
                && s.Direction != 0) ? "Escalator" : "Stairs";
        int distance = Math.Abs(x - (landing?.ToX ?? lobby.X));
        return $"{FloorName(floor)}  ·  {link} {distance} {(distance == 1 ? "bay" : "bays")} away  ·  " +
            (d.IsOperations ? $"{d.Capacity} job slots" : $"Queue {d.QueueLimit}");
    }
}
