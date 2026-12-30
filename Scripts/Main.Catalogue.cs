using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private OptionButton _catalogueCategory = null!, _catalogueFilter = null!, _catalogueEntry = null!;
    private OptionButton _shopGroup = null!, _homeTenure = null!, _catalogueSort = null!;
    private AcceptDialog _catalogueDialog = null!;
    private RichTextLabel _catalogueText = null!;
    private string _catalogueContext = "";
    private readonly List<(FacilityDefinition Definition, Label State)> _cardStates = [];

    private void RefreshCatalogueUnlocks()
    {
        var context = $"{World.Rank}:{Session.ExpansionRestricted}:{Session.CareerEnded}:{Session.LocationId}:{Session.SiteId}:" +
            $"{Session.HousingBudgetLimit("Home")}:{Session.HousingBudgetLimit("Condo")}";
        if (context == _catalogueContext)
        {
            RefreshCardBudget();
            return;
        }
        _catalogueContext = context;
        bool importsChanged = _serviceTabs["worldwide"].Visible != WorldwideOpen;
        RefreshCollections();
        if (importsChanged && _sidebarCategory == "Worldwide") PopulateLocalFilter();
        if (importsChanged && _sidebarCategory == "Decor") OpenDecorPage(_piecesPage, opening: true);
        RefreshRoomList();
        if (_catalogueDialog?.Visible == true) RefreshCatalogueEntry();
    }

    // The first Rooms view is ordinary browsing. Its search and All
    // buildings retain the entire catalogue, including specialist groups.
    private void PopulateCategoryFilter()
    {
        bool rooms = _sidebarCategory == "Rooms";
        _catalogueCategory.Clear();
        _catalogueCategory.AddItem(rooms ? "Browse rooms" : "All categories");
        if (rooms) _catalogueCategory.AddItem("All buildings");
        foreach (var category in Catalog.Definitions.Select(CatalogueGroup).Distinct().Order())
        {
            _catalogueCategory.AddItem(category);
            _catalogueCategory.SetItemMetadata(_catalogueCategory.ItemCount - 1, category);
        }
    }

    private void BuildCatalogueFilters(VBoxContainer body)
    {
        _catalogueCategory = new OptionButton { FitToLongestItem = false, ClipText = true };
        PopulateCategoryFilter();
        _catalogueCategory.ItemSelected += _ => RefreshRoomList(); body.AddChild(_catalogueCategory);
        _catalogueFilter = new OptionButton { FitToLongestItem = false, ClipText = true };
        foreach (var filter in new[] { "All facilities", "Unlocked here", "Management models" }) _catalogueFilter.AddItem(filter);
        _catalogueFilter.ItemSelected += _ => RefreshRoomList(); body.AddChild(_catalogueFilter);
        _favoriteHomesOnly = Button("Favorites only", RefreshRoomList, "Show starred homes in the selected tenure.");
        _favoriteHomesOnly.ToggleMode = true;
        _favoriteHomesOnly.FocusMode = FocusModeEnum.All;
        _favoriteHomesOnly.Icon = HudIcon("star", 16, Gold);
        _favoriteHomesOnly.Visible = false;
        body.AddChild(_favoriteHomesOnly);
        _catalogueSort = CatalogueSelector("ShopOrder", "Local first", ["Sort by name", "Lowest cost first", "Fewest bays first", "Sort by rank"]);
        body.AddChild(_catalogueSort);
        var guide = Button("Facility guide", () =>
        {
            var id = CardCatalogueOpen && !_roomList.HasNode(ActiveDefinition)
                ? (FilteredCatalogue().FirstOrDefault() ?? Catalog.Definitions.FirstOrDefault(InSidebarCategory))?.Id
                : ActiveDefinition;
            if (id != null) OpenCatalogueEntry(id);
        }, "Costs, capacity, access, unlocks and current operating coverage.");
        guide.FocusMode = FocusModeEnum.All;
        body.AddChild(guide);
    }

    private OptionButton CatalogueSelector(string name, string first, IEnumerable<string> options)
    {
        var picker = new OptionButton
        {
            Name = name, Visible = false, FitToLongestItem = false, ClipText = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        picker.AddItem(first);
        foreach (var option in options) picker.AddItem(option);
        picker.ItemSelected += index =>
        {
            picker.TooltipText = picker.GetItemText((int)index);
            RefreshRoomList();
        };
        return picker;
    }

    private static string ShopRole(FacilityDefinition d) => TowerCanvas.HasStoreVariants(d.Id)
        ? $"{d.Operations.Capacity} shoppers · {TowerCanvas.StoreVariantCount} storefronts. Move the preview to change the design." : d.Description;

    private static string SearchTerms(string text) => text.Replace("’", "").Replace("'", "").Replace('-', ' ')
        .Replace("é", "e", StringComparison.OrdinalIgnoreCase).Replace("ê", "e", StringComparison.OrdinalIgnoreCase);

    private IEnumerable<FacilityDefinition> FilteredCatalogue()
    {
        bool shops = _sidebarCategory == "Shops";
        string[] words = SearchTerms(_search.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string? exactHotel = _sidebarCategory == "Hotel" && Catalog.TryGet(_search.Text.Trim(), out var exact) && IsHotel(exact!)
            ? exact!.Id : null;
        bool browseRooms = _sidebarCategory == "Rooms" && _catalogueCategory.Selected == 0 && words.Length == 0;
        string? group = !UsesCards && _catalogueCategory.Selected > 0 &&
            _catalogueCategory.GetItemMetadata(_catalogueCategory.Selected).VariantType == Variant.Type.String
            ? _catalogueCategory.GetItemMetadata(_catalogueCategory.Selected).AsString() : null;
        bool Matches(FacilityDefinition d)
        {
            if (!InSidebarCategory(d) || exactHotel != null && d.Id != exactHotel) return false;
            if (CollectionBrowser && !MatchesLocalFilter(d.Local!)) return false;
            if (_sidebarCategory == "Hotel" && _favoriteHotelsOnly.ButtonPressed && !_favoriteHotels.Contains(d.Id)) return false;
            if (shops && _shopGroup.Selected > 0 && d.Shop?.Group != _shopGroup.GetItemText(_shopGroup.Selected)) return false;
            if (_sidebarCategory == "Residential" && _homeTenure.Selected > 0 &&
                d.Operations.Model != (_homeTenure.Selected == 1 ? "Home" : "Condo")) return false;
            if (_sidebarCategory == "Residential" && _favoriteHomesOnly.ButtonPressed && !_favoriteHomes.Contains(d.Id)) return false;
            if (_sidebarCategory == "Leisure" && _favoriteLeisureOnly.ButtonPressed && !_favoriteLeisure.Contains(d.Id)) return false;
            if (_sidebarCategory == "Services" && _favoriteServicesOnly.ButtonPressed && !_favoriteServices.Contains(d.Id)) return false;
            if (_sidebarCategory == "Offices" && _favoriteOfficesOnly.ButtonPressed && !_favoriteOffices.Contains(d.Id)) return false;
            if (browseRooms && (IsHotel(d) || d.Dining != null || d.Leisure != null || d.Service != null || d.Office != null ||
                d.Local?.Role is "Office" or "Service" or "Leisure" or "Decor room" || DecorCatalog.IsRoom(d.Id) || UtilityCatalog.IsRoom(d.Id))) return false;
            if (group != null && CatalogueGroup(d) != group) return false;
            if (_catalogueFilter.Selected == 1 && CatalogueGate(d).Length > 0) return false;
            if (_catalogueFilter.Selected == 2 && (UsesCards ? CatalogueGate(d).Length == 0 : !HasManagementLifecycle(d))) return false;
            if (words.Length == 0) return true;
            if (CollectionBrowser)
            {
                var room = d.Local!;
                string text = SearchTerms($"{d.Id} {LocalTerms(room)}");
                return words.All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
            }
            // "Residential" is a category request even though it also occurs in "Presidential".
            if (words.Length == 1 && words[0].Equals("Residential", StringComparison.OrdinalIgnoreCase))
                return IsHousing(d);
            var terms = $"{d.Id} {d.Name} {(d.Service == null ? d.Category : CatalogueGroup(d))} {d.Operations.Model}";
            if (d.Local is { } local) terms += " " + LocalTerms(local);
            if (d.Utility is { } utility) terms += " " + UtilityTerms(utility);
            if (DecorCatalog.IsRoom(d.Id)) terms += " " + DecorCatalog.Get(d.Id).Group + " " + d.Description;
            if (d.Id == "shop") terms += " Corner Store Corner Shop";
            if (d.Id == "subway") terms += " " + SubwayTerms;
            if (IsHotel(d)) terms += HotelCatalog.Find(d.Id) is { } h
                ? $" Hotel {h.Group} {h.Beds} {h.Description} {h.Coverage} {d.Width}x{d.Height} " + (h.IsService ? "" : "guest accommodation booking nightly")
                : " guest rooms accommodation booking nightly";
            if (IsHousing(d)) terms += " Residential housing " +
                (d.Operations.Model == "Home" ? "apartments rental lease" : "condominiums ownership buyer sale") +
                (d.Id == "studio" ? " Studio Apartment" : "") + (d.Height == 2 ? " duplex two storey upstairs stair" : "") +
                $" {d.Description} {string.Join(' ', d.Residential?.Preferences ?? [])}";
            if (d.Shop is { } p) terms += $" {p.Group} {p.Need} {p.Basket} {string.Join(' ', p.Tags)}";
            if (d.Service is { } service) terms += " " + ServiceTerms(service);
            if (IsOffice(d) && d.Local == null) terms += " " + OfficeTerms(d);
            if (d.Leisure is { } activity) terms += " " + LeisureTerms(activity);
            else if (IsLeisure(d) && d.Local == null) terms += " Leisure Classic";
            if (d.Dining is { } venue)
            {
                terms += $" {venue.Group} {venue.Mode} {venue.Need} {string.Join(' ', venue.Tags)}";
                if (venue.Mode is "Mixed" or "Pickup") terms += " takeaway take away pickup";
                if (venue.Mode is "Table" or "Counter") terms += " service";
                foreach (var item in _rules.ProductsForFacility(d.Id)) terms += " " + item.Name;
            }
            terms = SearchTerms(terms);
            return words.All(word => terms.Contains(word, StringComparison.OrdinalIgnoreCase));
        }
        var results = (CollectionBrowser ? SelectedCollection.Select(r => Catalog.Get(r.Id)) : Catalog.Definitions).Where(Matches);
        if (_sidebarCategory == "Transport") return results.OrderByDescending(d => d.Id == "subway");
        if (!UsesCards) return results;
        if (_sidebarCategory == DiningCategory) results = FilterDining(results);
        if (_sidebarCategory == "Services") results = FilterServices(results);
        if (_sidebarCategory == "Utilities") results = FilterUtilities(results);
        if (_sidebarCategory == "Hotel") results = FilterHotel(results);
        if (_sidebarCategory == "Offices") results = FilterOffices(results);
        if (_sidebarCategory == "Leisure") results = FilterLeisure(results);
        return _catalogueSort.Selected switch
        {
            1 => results.OrderBy(d => d.Service?.Name ?? d.Name, StringComparer.OrdinalIgnoreCase),
            2 => results.OrderBy(d => d.CostMinor),
            3 => results.OrderBy(d => d.Width),
            4 => results.OrderBy(SiteRank),
            _ when CollectionBrowser => results,
            _ => results.OrderBy(d => d.Local == null ? 3 : d.Local.OriginId == Session.LocationId ? 0 : d.Local.Country == HomeCountry ? 1 : 2)
                .ThenBy(SiteRank)
        };
    }

    // Detailed cards are ordinary room buttons. Their name is still the catalogue ID
    // used by SetTool, the blueprint planner, inspection and the construction ledger.
    private Button CatalogueCard(FacilityDefinition d, string gate)
    {
        var card = Button("", () =>
        {
            if (!CardCatalogueOpen || !InSidebarCategory(d)) return;
            if (CatalogueGate(d).Length != 0) { OpenCatalogueEntry(d.Id); return; }
            SetTool("room", d.Id);
        }, CatalogueDescription(d));
        card.Name = d.Id;
        card.AccessibilityName = d.Service?.Name ?? d.Name;
        card.Pressed += card.ReleaseFocus;
        card.FocusMode = FocusModeEnum.All;
        card.ToggleMode = gate.Length == 0;
        if (card.ToggleMode) card.SetPressedNoSignal(ActiveTool == "room" && ActiveDefinition == d.Id);
        var selected = Box("173e57", "66d9ff");
        selected.BorderWidthLeft = 4;
        card.AddThemeStyleboxOverride("pressed", selected);
        card.AddThemeStyleboxOverride("hover_pressed", selected);
        var focus = Box("14263c", "ffca74");
        focus.DrawCenter = false;
        card.AddThemeStyleboxOverride("focus", focus);

        bool home = IsHousing(d), hotel = IsHotel(d);
        bool fullImage = d.Local != null || _sidebarCategory == "Utilities" || hotel || d.Dining != null || d.Leisure != null
            || d.Service != null || d.Office != null || d.Id is "subway" or "office" || TowerCanvas.HasStoreVariants(d.Id);
        var body = Column(home || IsOffice(d) || d.Leisure != null || d.Service != null || d.Id == "subway" ? 2 : 4);
        body.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(body);
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        body.OffsetLeft = 10;
        body.OffsetRight = -10;
        body.OffsetTop = 10;
        // The text wraps at the current rail width. Reflow on scrollbar or UI scale changes.
        body.MinimumSizeChanged += () => card.CustomMinimumSize = new Vector2(0, body.GetCombinedMinimumSize().Y + 20);
        var interior = PropertyPhoto(d.Id);
        var cardImage = new TextureRect { Name = "Interior", Texture = interior,
            MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, home ? (d.Height == 2 ? 92 : 56) : hotel ? d.Height == 2 ? 132 : 86 :
                fullImage ? MathF.Round(174f * interior.GetHeight() / interior.GetWidth()) : 54),
            TextureFilter = TextureFilterEnum.Nearest,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = home || fullImage
                ? TextureRect.StretchModeEnum.KeepAspectCentered : TextureRect.StretchModeEnum.KeepAspectCovered };
        body.AddChild(cardImage);
        if (d.Office?.PackId == "media_duplex") AnimateBroadcastCard(cardImage, d);
        else if (d.Office != null) PreviewSuiteLayouts(card, cardImage, d);
        var title = Row(6);
        title.MouseFilter = MouseFilterEnum.Ignore;
        if (d.Shop != null || d.Dining != null) title.AddChild(FacilityMark(d, 28));
        var name = Heading(card.AccessibilityName, d.Local != null ? 19 : 22);
        if (d.Local is { } origin) card.AccessibilityName += $" · {origin.Role} · {origin.Origin}";
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.AddChild(name);
        if (home) title.AddChild(HomeFavoriteButton(d));
        if (hotel) title.AddChild(FavoriteStar(d.Id,d.Name,_favoriteHotels,_hotelFavoritesPath,_favoriteHotelsOnly));
        if (_sidebarCategory == "Services" || d.Local?.Role == "Service" || d.Service is { IsOperations: true })
            title.AddChild(FavoriteStar(d.Id, card.AccessibilityName, _favoriteServices, _favoriteServicesPath,
                d.Service is { IsOperations: true } ? _favoriteCrewsOnly : _favoriteServicesOnly));
        if (IsOffice(d)) title.AddChild(FavoriteStar(d.Id, d.Name, _favoriteOffices, _favoriteOfficesPath, _favoriteOfficesOnly));
        if (IsLeisure(d)) title.AddChild(FavoriteStar(d.Id, d.Name, _favoriteLeisure, _favoriteLeisurePath, _favoriteLeisureOnly));
        if (d.Local?.Role == "Decor room") title.AddChild(FavoriteStar(d.Id, d.Name, _decorFavorites, _decorFavoritesPath, _decorStars));
        body.AddChild(title);
        var rule = _rules.For(d.Id)!;
        if (d.Local is { } local) LocalCard(body, d, local, rule);
        else if (d.Id == "subway") SubwayCard(body, d, rule);
        else if (_sidebarCategory == "Services" || d.Service is { IsOperations: true }) ServiceCard(body, d, rule);
        else if (_sidebarCategory == "Utilities") UtilityCard(body, d, rule);
        else if (IsOffice(d)) OfficeCard(body, d, rule);
        else if (d.Leisure is { } activity) LeisureCard(body, d, activity, rule);
        else if (_sidebarCategory is DiningCategory or "Leisure")
            VenueCard(body, d, rule);
        else if (hotel) HotelCard(body,d,rule);
        else if (home)
        {
            string model = rule.Model == "Home" ? "Rental" : "Ownership";
            body.AddChild(Wrap($"{model}  ·  1 household", 14, Accent));
            body.AddChild(Wrap($"{HomeLimit(rule.Capacity)}  ·  {d.Width} × {d.Height}", 14));
            body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}", 15, new Color("a5eac5")));
            body.AddChild(Wrap(HousingPrice(d), 14));
            body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)}/day", 13, Muted));
            if (rule.PriceMinor > Session.HousingBudgetLimit(rule.Model))
                body.AddChild(Wrap($"Above budget. Ask at most {HomeBudget(rule.Model)}.", 13, new Color(Gold)));
            if (d.Height == 2) body.AddChild(Wrap("Needs space on both floors", 13, new Color(Gold)));
        }
        else if (d.Shop is { } shop)
        {
            body.AddChild(Wrap($"{ExactMoney(d.CostMinor)}   ·   {d.Width} × {d.Height}", 15, new Color("a5eac5")));
            body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)}/day  ·  {rule.Staff} staff", 13, Muted));
            body.AddChild(Wrap($"{shop.Basket}  ·  {shop.Need.Capitalize()}", 14, Accent));
            body.AddChild(Wrap(ShopRole(d), 13, Muted));
        }
        else if (_sidebarCategory == "Decor")
        {
            body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}  ·  {d.Width} × {d.Height}", 14, Accent));
            body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)} / day", 13, Muted));
        }
        var state = Wrap("", 14);
        state.Name = "Availability";
        body.AddChild(state);
        _cardStates.Add((d, state));
        UpdateCardState(state, d, gate);
        return card;
    }

    private string StaySummary(FacilityDefinition d)
    {
        var rule = _rules.For(d.Id)!;
        string guests = rule.Capacity == 1 ? "1 guest" : $"{rule.Capacity} guests";
        string nights = rule.StayDays == 1 ? "1 night" : $"{rule.StayDays} nights";
        return $"{guests}  ·  {nights}";
    }

    private string HousingPrice(FacilityDefinition d)
    {
        var rule = _rules.For(d.Id)!;
        return rule.Model == "Home" ? $"Rent {ExactMoney(rule.PriceMinor)}/day"
            : $"Sale {ExactMoney(rule.PriceMinor)} once";
    }

    private void UpdateCardState(Label state, FacilityDefinition d, string gate)
    {
        bool affordable = BuildingSession.World.CashMinor >= d.CostMinor;
        int rank = d.Id == "subway" ? SubwayRank(d) : SiteRank(d);
        var text = gate.Length == 0 ? $"Rank {rank}  ·  " + (affordable ? "Available" : "Insufficient funds")
            : IsHousing(d) ? $"Rank {rank}  ·  Locked"
            : d.Id == "subway" ? $"Rank {rank}  ·  Locked\n{gate}" : gate;
        if (state.Text == text) return;
        state.Text = text;
        state.AddThemeColorOverride("font_color", gate.Length == 0 && affordable ? Accent : new Color("ffcb83"));
    }

    private void RefreshCardBudget()
    {
        if (!CardCatalogueOpen) return;
        foreach (var (definition, state) in _cardStates)
            UpdateCardState(state, definition, CatalogueGate(definition));
    }

    private static bool HasManagementLifecycle(FacilityDefinition d) => d.Local != null || d.Operations.Model is "Office" or "Home" or "Condo" or "Food" or "Shop" or "Hotel" or "Service" or "Leisure" || d.Service != null || UtilityCatalog.IsRoom(d.Id);

    private string CatalogueGate(FacilityDefinition d)
    {
        if (!AvailableAtLocation(d)) return d.Local!.Worldwide && HomeCountry.Length > 0
            ? "Worldwide requires rank 6 · Global Icon." : $"Choose a location in {d.Local.Country} to build this room.";
        if (Session.CareerEnded) return "Career ended. Load a save or start a new district.";
        if (Session.ExpansionRestricted) return "Expansion paused. Restore a nonnegative cash balance.";
        var rank = SiteRank(d);
        if (World.Rank < rank) return $"Requires rank {rank}. Current rank {World.Rank}.";
        var gate = d.Id switch {
            "subway" => _locations.ValidateSubway(Session.LocationId, Session.SiteId, World.Rank),
            "dock" => _locations.ValidateDock(Session.LocationId, Session.SiteId, World.Rank),
            _ => new CommandResult(true, "")
        };
        return gate.Success ? "" : gate.Message;
    }

    private static string ModelCoverage(string model) => model switch {
        "Office" or "Home" => "Inspect agreed rent, lease renewals, returning members and neighborhood demand.",
        "Condo" => "Persistent ownership, physical purchase and returning residents. Reacquisition refunds the recorded purchase price.",
        "Food" => "Selectable original café offerings, frozen quotes, physical queues, timed service and payment on completion. Lunch demand rises from 11:00 to 14:00. An open public restroom within six bays on this floor supports café demand.",
        "Service" => "Workers physically travel from this depot to clean and repair rooms, then return. Staffing bounds concurrent jobs.",
        "Utility" => "The original plant adds utility capacity while open, staffed and accessible.",
        "Security" => "A staffed Security Office provides security coverage and sends reachable officers to handle assistance requests.",
        "Public" => "Structural circulation. Ground lobbies provide the entrance used by physical routes; atria are public room shells.",
        "Shop" => "Player-operated retail. Customers share a limited budget across visits. A receipt and supply cost post together after service. Accepted orders keep their price.",
        "Cinema" => "Initial prototype: periodic audience and three durations. Persistent screenings, tickets and cancellation remain unfinished.",
        "Event" => "Initial prototype: paid preparation and a timed audience. Persistent venue bookings and the full event lifecycle remain unfinished.",
        "Advertising" => "Initial prototype: daily exposure income. Durable advertising contracts and purchased campaigns remain unfinished.",
        "Parking" => "Initial prototype: routed drivers and departure fees. Vehicle capacity and advanced access remain unfinished.",
        "Terminal" => "Infrastructure incomplete: this prototype creates routed visitor batches. Platforms, scheduled trains or boats, and terminal capacity are not implemented.",
        _ => "Operating coverage has not been verified."
    };

    private string CatalogueDescription(FacilityDefinition d)
    {
        var rule = _rules.For(d.Id)!;
        var gate = CatalogueGate(d);
        if (d.Local is { } local) return LocalGuide(d, local, rule, gate);
        if (DecorCatalog.IsRoom(d.Id))
        {
            var design = DecorCatalog.Get(d.Id);
            return $"{d.Name}  ·  {design.Group}\n{d.Description}\n\n" +
                $"Build {ExactMoney(design.CostMinor)}   ·   Upkeep {ExactMoney(design.UpkeepMinor)} / day\n" +
                $"{d.Width} bays × {d.Height} floors   ·   Rank {GameSession.RequiredRank(d)}\n" +
                $"{design.Capacity} places including {design.Seats} seats. No admission charge.\n" +
                "Keep a route between the lobby and the bottom-left bay. " + RoomTransportHint;
        }
        if (d.Id == "subway") return SubwayGuide(d, rule, gate);
        if (UtilityCatalog.Find(d.Id) is { } utility) return UtilityGuide(utility, gate);
        if (d.Dining != null) return DiningGuide(d, rule, gate);
        if (d.Service is { } service) return ServiceGuide(service, rule, gate);
        if (IsOffice(d)) return OfficeGuide(d, rule, gate);
        if (d.Leisure is { } venue) return LeisureGuide(venue, rule, gate);
        if (IsHotel(d)) return HotelGuide(d,rule,gate);
        if (IsHousing(d))
        {
            string policy = rule.Model == "Home"
                ? $"Rental apartment. The household agrees to daily rent for a {_rules.Management.LeaseDays}-day lease."
                : "The buyer pays once on arrival. A household moving from a rental pays on transfer. No rent is due. Reacquisition refunds the recorded purchase price.";
            return $"{d.Name} · {d.Id}\nResidential · 1 household · {HomeLimit(rule.Capacity)}\n{d.Description}\n\n" +
                $"BUILD\nConstruction {ExactMoney(d.CostMinor)} · {d.Width} bays × {d.Height} {(d.Height == 1 ? "floor" : "floors")}\n" +
                (gate.Length > 0 ? gate : $"Rank {GameSession.RequiredRank(d)} · Supported space and sufficient funds required.") +
                (d.Height == 2 ? "\nThe public entrance is at bottom left. A private stair connects the upper floor. "
                    : "\nThe entrance is at the leftmost bay. ") + RoomTransportHint +
                $"\n\nOPERATE\n{HousingPrice(d)} · Daily upkeep {ExactMoney(rule.UpkeepMinor)}\n{policy}\n" +
                $"Applicants can pay up to {HomeBudget(rule.Model)}. Residents need utilities and a route from a ground lobby.\n\n" +
                $"{HomeCashExample(d, rule)}\n\nNEIGHBORHOOD\n{HomePreferences(d.Residential!)}{NeighborhoodGuidance(d.Id, rule.Model)}";
        }
        var coverage = d.Id == "public-restroom" ? "Supports cafés within six bays on the same floor while clean, open and accessible. The service raises demand by up to 12 points." : ModelCoverage(rule.Model);
        if (d.Shop is { } shop)
            coverage = $"{shop.Group} · {shop.Basket} · {shop.Need.Capitalize()}\n{ShopRole(d)}\n{coverage}\n" +
                $"Browse {shop.BrowseSeconds}s · default checkout {rule.ServiceSeconds}s · goods {shop.GoodsPercent}% of suggested price\n" +
                $"Wait between purchases for the same need {shop.CooldownHours}h. Residents share a household spending limit." +
                (shop.Basket == "Luxury" ? " Luxury shoppers expect at least 80% cleanliness and condition." : "");
        var placement = d.Id switch {
            "dock" => "Ground waterfront in Hawaii only; a waterfront site and location rank requirement apply.",
            "parking" => "Basements only.",
            "lobby" => "Drag on G. Extend an adjoining lobby of the same height. Upper rows stay open. Lay the first slab above the ceiling.",
            _ => "Choose a supported floor with a route from a ground lobby. The entrance is the bottom-left bay."
        };
        if (d.Id != "lobby") placement += " " + RoomTransportHint;
        var requiredRank = d.Id == "dock" ? Math.Max(GameSession.RequiredRank(d), _locations.DockMinimumRank) : GameSession.RequiredRank(d);
        var price = d.Id == "lobby" ? string.Join("\n", Enumerable.Range(1, 3).Select(h =>
            $"{h}-floor lobby · {ExactMoney(Catalog.GetLobby(h).CostPerBayMinor)} per bay"))
            : $"{d.Width} × {d.Height} bays/floors · {FinanceMoney(d.CostMinor)}";
        return $"{d.Name} · {d.Id}\n{d.Category} · {rule.Model}\n\n{coverage}\n\n"
            + $"BUILD\n{price}\nRank {requiredRank} or later. {(gate.Length == 0 ? "Unlocked at this site; footprint and funds are checked when placing." : gate)}\n{placement}\n\n"
            + $"OPERATE\nCapacity {rule.Capacity} · minimum staff {rule.Staff}\nDaily upkeep {FinanceMoney(rule.UpkeepMinor)} + {FinanceMoney(rule.StaffSalaryMinor)} per hired staff\nDefault asking price {FinanceMoney(rule.PriceMinor)} · hours {rule.OpenHour:00}:00–{rule.CloseHour:00}:00\n"
            + $"Requires public access, utility capacity and maintained condition/cleanliness. Service workers also need a physical route.\n{d.Operations.AccessRule}\n\n"
            + $"NEIGHBORHOOD\n{NeighborhoodGuidance(d.Id, rule.Model)}";
    }

    private static string NeighborhoodGuidance(string id, string model) => model switch
    {
        "Food" => "A nearby café makes a convenient lunch stop for offices. Homes and hotel rooms benefit from its service and hear some kitchen noise.",
        "Shop" => "Nearby homes and hotel rooms gain convenience while the shop can serve them.",
        "Public" when id == "public-restroom" => "Place on the café floor with at most six bays between the two frontages.",
        "Public" when id == "atrium" => "An accessible atrium improves convenience for nearby offices, homes and hotel rooms on both storeys.",
        "Cinema" or "Event" or "Leisure" => "Audience noise reaches nearby homes and hotel rooms while patrons occupy the venue. Leave space between entertainment and sleeping areas.",
        "Utility" or "Parking" or "Terminal" => "This facility creates noise while operating. A buffer of six empty bays or two floors clears the effect on nearby homes and hotel rooms.",
        "Home" or "Hotel" or "Condo" => "Place near shops, cafés or an atrium and allow space from noisy facilities. Facility controls show each source and offer acoustic insulation to halve incoming noise.",
        "Public" when id == "public-restroom" => "Provides restroom service to nearby cafés.",
        "Office" => "An accessible café or atrium nearby raises office demand and its hourly satisfaction target.",
        _ => "This facility has no direct neighborhood effect."
    };

    private void BuildCatalogueDialog()
    {
        _catalogueDialog = Dialog("Facility guide", new Vector2I(760, 760), out var body);
        _catalogueEntry = new OptionButton();
        _catalogueEntry.ItemSelected += _ => RefreshCatalogueEntry(); body.AddChild(_catalogueEntry);
        _officeGuideArt = new TextureRect { Visible = false, MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest };
        body.AddChild(_officeGuideArt);
        _catalogueText = new RichTextLabel { FitContent = true, BbcodeEnabled = false, SelectionEnabled = true };
        body.AddChild(_catalogueText);
        body.AddChild(Button("Select for construction", () => {
            var d = Catalog.Get(_catalogueEntry.GetSelectedMetadata().AsString()); var gate = CatalogueGate(d);
            if (gate.Length > 0) { SetStatus(gate); return; }
            _catalogueDialog.Hide();
            if (d.Local == null && IsHousing(d) && (_sidebarCategory != "Residential" || !_roomList.HasNode(d.Id)))
                ShowBuildCategory("Residential");
            SetTool("room", d.Id);
        }));
    }

    private void RefreshCatalogueEntry()
    {
        var d = Catalog.Get(_catalogueEntry.GetSelectedMetadata().AsString());
        _catalogueText.Text = CatalogueDescription(d);
        _officeGuideArt.Visible = d.Local != null || d.Office != null || UtilityCatalog.IsRoom(d.Id);
        if (!_officeGuideArt.Visible) return;
        var image = PropertyPhoto(d.Id);
        _officeGuideArt.Texture = image;
        _officeGuideArt.CustomMinimumSize = new Vector2(0, Math.Min(image.GetHeight(), 680f * image.GetHeight() / image.GetWidth()));
    }

    private void OpenCatalogueEntry(string id)
    {
        _catalogueEntry.Clear();
        foreach (var d in Catalog.Definitions.Where(AvailableAtLocation))
        {
            _catalogueEntry.AddItem(d.Local is { } local ? $"{d.Name} · {local.Origin}" : d.Service?.Name ?? d.Name);
            int index = _catalogueEntry.ItemCount - 1;
            _catalogueEntry.SetItemMetadata(index, d.Id);
            if (d.Id == id) _catalogueEntry.Select(index);
        }
        RefreshCatalogueEntry(); _catalogueDialog.PopupCentered();
    }
}
