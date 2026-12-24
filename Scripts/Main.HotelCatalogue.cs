using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private readonly Dictionary<string,Button> _hotelTabs = new();
    private readonly HashSet<string> _favoriteHotels = new(StringComparer.Ordinal);
    private string _hotelFilter = "all", _hotelFavoritesPath = "";
    private VBoxContainer _hotelTabBar = null!;
    private Button _favoriteHotelsOnly = null!;

    private void LoadHotelFavorites()
    {
        _hotelFavoritesPath = Path.Combine(Path.GetDirectoryName(_favoriteHomesPath)!, "hotel-favorites.txt");
        _favoriteHotels.Clear();
        try
        {
            if (!File.Exists(_hotelFavoritesPath)) return;
            foreach (var id in File.ReadLines(_hotelFavoritesPath))
                if (Catalog.TryGet(id, out var d) && d != null && IsHotel(d)) _favoriteHotels.Add(id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read hotel favorites. " + e.Message);
        }
    }

    private Control BuildHotelTabs()
    {
        _hotelTabBar = BuildGroupFilters("Hotel", ["Guest Rooms","Suites","Hotel Services"], _hotelTabs, key =>
        {
            if (key == _hotelFilter) return;
            if (ActiveTool == "room") SetTool("select");
            _hotelFilter = key;
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        },out var grid,out _favoriteHotelsOnly);
        foreach (var button in _hotelTabs.Values)
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            button.CustomMinimumSize = new(0,39);
        }
        return _hotelTabBar;
    }

    private IEnumerable<FacilityDefinition> FilterHotel(IEnumerable<FacilityDefinition> matches)
    {
        var rooms = matches.ToArray();
        static bool Match(FacilityDefinition d, string key) => key == "all" ||
            (HotelCatalog.Find(d.Id)?.Group ?? "Guest Rooms").Equals(key,StringComparison.OrdinalIgnoreCase);
        foreach (var (key,tab) in _hotelTabs)
        {
            HighlightSidebarTab(tab,key == _hotelFilter);
            int count = rooms.Count(d => Match(d,key));
            if (key == "all") tab.Text = $"All  {count}";
            DistrictHints.Set(tab,$"{tab.AccessibilityName}  ·  {count} designs");
        }
        return rooms.Where(d => Match(d,_hotelFilter)).OrderByDescending(d => d.Id == "hotel-room");
    }

    private void HotelCard(VBoxContainer body, FacilityDefinition d, BusinessRule rule)
    {
        var design = HotelCatalog.Find(d.Id);
        bool service = design?.IsService == true;
        body.AddChild(Wrap(service ? $"Hotel Services  ·  {rule.Staff} staff" : StaySummary(d),14,Accent));
        if (service) body.AddChild(Wrap(design!.Coverage,14));
        else if (design != null) body.AddChild(Wrap(design.Beds,14));
        body.AddChild(Wrap($"Build cost {ExactMoney(d.CostMinor)}",15,new Color("a5eac5")));
        if (!service) body.AddChild(Wrap($"Nightly rate {ExactMoney(rule.PriceMinor)}",14));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)}/day",14,Muted));
        if (service) body.AddChild(Wrap($"Wages {ExactMoney(rule.StaffSalaryMinor * rule.Staff)}/day at full staff",13,Muted));
        string coverage = d.Id switch
        {
            "hotel-breakfast" => "Guests  ·  06:00 to 11:00",
            "hotel-laundry" or "hotel-housekeeping" => "Staff access to rooms",
            "hotel-pantry" => "Delivery route to rooms",
            "hotel-lounge" => "Club guests only",
            "hotel-reception" or "hotel-luggage" => "Lobby and guest room access",
            "hotel-concierge" => "Guests and nearby dining",
            "hotel-executive-club-room" => "Club plan needs lounge access",
            "hotel-step-free-double" => "Level path or lift required",
            _ => "Lobby route and utilities"
        };
        body.AddChild(Wrap($"{d.Width} × {d.Height} · " + (service ? "Hotel facility" :
            design == null ? "Guest room" : $"Clean {design.CleanMinutes} min"),13,Muted));
        body.AddChild(Wrap(coverage,13,Muted));
    }

    private string HotelGuide(FacilityDefinition d, BusinessRule rule, string gate)
    {
        var design = HotelCatalog.Find(d.Id);
        string uses = design?.IsService == true
            ? $"{design.Staff} staff  ·  {design.Coverage}\nWages {ExactMoney(rule.StaffSalaryMinor)}/staff per day"
            : $"{StaySummary(d)}  ·  {design?.Beds ?? "Original layout"}\nNightly rate {ExactMoney(rule.PriceMinor)} for the entire unit" +
                (design != null ? $"\nReset after checkout takes {design.CleanMinutes} staff minutes plus travel." : "");
        return $"{d.Name}  ·  {design?.Group ?? "Guest Rooms"}\n{d.Description}\n\n" +
            $"Rank {GameSession.RequiredRank(d)}   ·   {d.Width} × {d.Height}   ·   {ExactMoney(d.CostMinor)} to build\nDaily upkeep {ExactMoney(rule.UpkeepMinor)}\n{gate}\n\n" +
            $"{uses}\n{rule.OpenHour:00}:00 to {rule.CloseHour:00}:00   ·   Lobby route and utilities\n\n" +
            "Select the built room in Manage to see its bookings or service activity. A staffed Housekeeping Station or Janitor Station can clean a guest room.";
    }
}
