using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private OptionButton _localFilter = null!;
    private Label _localCountry = null!, _worldwideStatus = null!;

    private string HomeCountry => LocalRoomCatalog.CountryFor(Session.LocationId);
    private bool WorldwideOpen => World.Rank >= LocalRoomCatalog.ImportRank && HomeCountry.Length > 0;
    private bool CollectionBrowser => _sidebarCategory is "Local" or "Worldwide";
    private IEnumerable<LocalRoom> LocalRooms => LocalRoomCatalog.ForLocation(Session.LocationId);
    private IEnumerable<LocalRoom> ImportedRooms => WorldwideOpen ? LocalRoomCatalog.ImportsFor(Session.LocationId) : [];
    private IEnumerable<LocalRoom> ThemedRooms => LocalRooms.Concat(ImportedRooms);
    private IEnumerable<LocalRoom> SelectedCollection => _sidebarCategory == "Worldwide" ? ImportedRooms : LocalRooms;
    private string CollectionFor(LocalRoom room) => room.Country == HomeCountry ? "Local" : "Worldwide";
    private bool AvailableAtLocation(FacilityDefinition d) =>
        d.Local == null || d.Local.Country == HomeCountry || d.Local.CanBuild(Session.LocationId, World.Rank);

    private int SiteRank(FacilityDefinition d) => d.Local?.RequiredRank(Session.LocationId) ?? GameSession.RequiredRank(d);

    private void RefreshCollections()
    {
        _localCountry.Text = HomeCountry;
        _worldwideStatus.Text = WorldwideOpen ? "Global Icon" : "Rank 6 · Global Icon";
        _sidebarChoices["Local"].Row.AccessibilityName = "Local · " + HomeCountry;
        _sidebarChoices["Worldwide"].Row.AccessibilityName = "Worldwide · " + _worldwideStatus.Text;
        // The Civic Center tutorial uses a neutral site with no collection.
        _sidebarChoices["Local"].Row.Visible = _sidebarChoices["Worldwide"].Row.Visible =
            _serviceTabs["local"].Visible = _leisureTabs["local"].Visible = HomeCountry.Length > 0;
        _serviceTabs["worldwide"].Visible = _leisureTabs["worldwide"].Visible = WorldwideOpen;
    }

    private void PopulateLocalFilter()
    {
        bool abroad = _sidebarCategory == "Worldwide";
        var rooms = SelectedCollection.ToArray();
        _sidebarPaletteTitle.Text = abroad ? "WORLDWIDE" : "LOCAL  ·  " + HomeCountry.ToUpperInvariant();
        _localFilter.Clear();
        _localFilter.AddItem($"All rooms ({rooms.Length})");
        foreach (var role in rooms.Select(r => r.Role).Distinct()) _localFilter.AddItem(role);
        foreach (var origin in rooms.Select(r => abroad ? r.Country : r.Origin).Distinct()) _localFilter.AddItem($"From {origin}");
        _localFilter.AddItem("New rooms");
        _localFilter.AddItem("Second collection");
        _localFilter.AddItem("Original rooms");
        _localFilter.Select(0);
        _localFilter.TooltipText = abroad ? "Browse by role, country or collection" : "Browse by role, city or collection";
    }

    private bool ShowCollectionFilters()
    {
        bool locked = _sidebarCategory == "Worldwide" && !WorldwideOpen;
        // A text query temporarily searches the entire collection. Clearing it restores the prior selection.
        _localFilter.Visible = CollectionBrowser && !locked && string.IsNullOrWhiteSpace(_search.Text);
        if (_sidebarCategory != "Worldwide") return true;
        _search.Visible = _ordinaryFilterButton.Visible = !locked;
        _ordinaryFilters.Visible = !locked && _ordinaryFilterButton.ButtonPressed;
        if (!locked) return true;

        _hotelSupport.Visible = false;
        _roomList.AddChild(Wrap("Rank 6  ·  Global Icon", 17, new Color(Gold)));
        _roomList.AddChild(Wrap("Unlock 240 designs from four other countries. Explore Local to see the rooms from your country.", 15));
        _roomList.AddChild(Button("View rank 6", () => OpenPrestige(selectedRank: LocalRoomCatalog.ImportRank)));
        _roomList.AddChild(Button("Browse local rooms", () => ShowBuildCategory("Local")));
        return false;
    }

    private bool MatchesLocalFilter(LocalRoom room)
    {
        if (_localFilter.Selected <= 0 || !string.IsNullOrWhiteSpace(_search.Text)) return true;
        return _localFilter.GetItemText(_localFilter.Selected) switch
        {
            "New rooms" => room.IsNew,
            "Second collection" => room.Collection == "Second",
            "Original rooms" => room.Collection == "Original",
            var choice => choice == room.Role || choice == $"From {(_sidebarCategory == "Worldwide" ? room.Country : room.Origin)}"
        };
    }

    private static string LocalTerms(LocalRoom room) =>
        $"{room.Name} {room.Role} from {room.Origin} {room.Country} {room.Hours} {room.Collection} " +
        (room.Collection == "Second" ? "collection" : "rooms");

    private static string LocalPeak(LocalRoom room) => $"Peak {room.Peak}  ·  {room.PeakPercent}%";

    private string LocalAccess(LocalRoom room) => !room.Worldwide ? "Home only" :
        room.Country == HomeCountry ? "Worldwide at rank 6" : $"Worldwide  ·  Home rank {room.Rank}";

    private static string LocalPrice(LocalRoom room, long price) => room.Role switch
    {
        "Office" or "Residential" => $"Rent {ExactMoney(price)} / day",
        "Hotel" => $"{ExactMoney(price)} / night",
        "Leisure" => $"{ExactMoney(price)} / ticket",
        "Service" or "Decor room" => "Free admission",
        _ => $"{ExactMoney(price)} / sale"
    };

    private static string LocalDemand(LocalRoom room) => room.Role switch
    {
        "Office" or "Residential" => $"{room.Demand}-day lease",
        "Hotel" => room.Demand == 1 ? "1 night per stay" : $"{room.Demand} nights per stay",
        _ => $"{room.Demand} visits / day"
    };

    private string LocalSummary(LocalRoom room, long roomId, long price) =>
        $"{room.Role}  ·  From {room.Origin}, {room.Country}\n{room.Description}\n" +
        $"Rank {room.RequiredRank(Session.LocationId)}  ·  {LocalAccess(room)}\n{LocalPrice(room, price)}  ·  {LocalDemand(room)}\n" +
        Session.TradingHours(roomId) + (room.HasVisitors ? $"  ·  {LocalPeak(room)}" : "");

    private void LocalCard(VBoxContainer body, FacilityDefinition d, LocalRoom room, BusinessRule rule)
    {
        body.AddChild(Wrap($"{room.Role}  ·  {room.Origin}" + (room.IsNew ? "  ·  New" : ""), 14, Accent));
        if (room.Country != HomeCountry) body.AddChild(Wrap(room.Country, 13, Accent));
        body.AddChild(Wrap(LocalAccess(room), 13, new Color(Gold)));
        body.AddChild(Wrap(room.Description, 13, Muted));
        string capacity = IsHousing(d) ? $"{HomeLimit(rule.Capacity)}  ·  1 household" : $"Capacity {rule.Capacity}";
        body.AddChild(Wrap($"{d.Width} × {d.Height}  ·  {capacity}", 14));
        body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}", 15, new Color("a5eac5")));
        body.AddChild(Wrap(LocalPrice(room, rule.PriceMinor), 14));
        body.AddChild(Wrap($"{room.Hours}  ·  {LocalDemand(room)}", 13));
        if (room.HasVisitors) body.AddChild(Wrap(LocalPeak(room), 13, Muted));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)} / day", 13, Muted));
        if (IsHousing(d) && rule.PriceMinor > Session.HousingBudgetLimit(rule.Model))
            body.AddChild(Wrap($"Above budget. Ask at most {HomeBudget(rule.Model)}.", 13, new Color(Gold)));
    }

    private string LocalGuide(FacilityDefinition d, LocalRoom room, BusinessRule rule, string gate) =>
        $"{d.Name}  ·  {room.Role}\nFrom {room.Origin}, {room.Country}  ·  {room.Collection} collection\n{room.Description}\n\n" +
        $"Build {ExactMoney(d.CostMinor)}  ·  {d.Width} bays × {d.Height} floor  ·  Rank {SiteRank(d)}  ·  {LocalAccess(room)}\n" +
        (gate.Length == 0 ? "Place the leftmost bay on a supported floor with a route to the lobby." : gate) +
        $"\n\n{LocalPrice(room, rule.PriceMinor)}  ·  {LocalDemand(room)}\nHours {room.Hours}" +
        (room.HasVisitors ? $"  ·  {LocalPeak(room)}" : "") +
        $"\nCapacity {rule.Capacity}  ·  {rule.Staff} staff  ·  Upkeep {ExactMoney(rule.UpkeepMinor)} / day\n" +
        (rule.Staff > 0 ? $"Wages {ExactMoney(rule.StaffSalaryMinor)} per staff member per day\n" : "") +
        (room.Role switch
        {
            "Hotel" => "Check-in begins at 15:00. Checkout is at 11:00. Provide housekeeping between stays.",
            "Office" or "Residential" => "New prices apply to future agreements. Current leases keep their agreed rent.",
            "Leisure" => "One ticket per visitor per opening, including overnight shows.",
            "Service" or "Decor room" => "Public visitors use the room at no charge.",
            _ => "Customers pay for completed orders. Accepted orders keep the quoted price."
        }) + (d.Dining == null ? "" : $"\n\n{DiningSeats(d.Dining)}\n" + string.Join("\n",
            _rules.ProductsForFacility(d.Id).Select(p => $"{p.Name}  ·  {ExactMoney(p.PriceFor(rule))}")));
}
