namespace VerticalDistrict.Core.Simulation;

// Only the primary cutaway treatment. None of these values is a simulation command.
public enum RoomVisualState { Quiet, SomePeople, Busy, Active, Vacant, Closed, Reserved, Dirty, Cleaning, Maintenance, Construction }
public enum RoomActivityPolicy { Office, Household, Hotel, Counter, Audience, Parking, Circulation, Dispatch, Plant, Restroom, ServiceOnly, Leisure, PublicService }
public enum RoomVacancyPolicy { None, Lease, Ownership, HotelInventory }

/// <summary>Presentation tuning only. Capacity and hours always come from live simulation rules.</summary>
public readonly record struct RoomVisualProfile(RoomActivityPolicy Activity,
    RoomVacancyPolicy Vacancy = RoomVacancyPolicy.None, int BusyPercent = 70, int RetainPercent = 55,
    int BusyFlow = 5, int RetainFlow = 3)
{
    public static RoomVisualProfile For(string definitionId) => definitionId switch
    {
        _ when LocalRoomCatalog.Find(definitionId) is { } room => room.Role switch
        {
            "Office" => new(RoomActivityPolicy.Office, RoomVacancyPolicy.Lease),
            "Residential" => new(RoomActivityPolicy.Household, RoomVacancyPolicy.Lease),
            "Hotel" => new(RoomActivityPolicy.Hotel, RoomVacancyPolicy.HotelInventory),
            "Shop" or "Restaurant" or "Café" => new(RoomActivityPolicy.Counter),
            _ => new(RoomActivityPolicy.Audience)
        },
        "office" => new(RoomActivityPolicy.Office, RoomVacancyPolicy.Lease),
        _ when OfficeCatalog.IsRoom(definitionId) => new(RoomActivityPolicy.Office, RoomVacancyPolicy.Lease, 75, 75),
        "micro-studio" or "commuter-studio" or "studio" or "twin-study-flat"
            or "bunk-room-family-flat" or "furnished-apartment" or "home-office-apartment" or "three-bedroom-family-flat"
            or "artists-loft" or "conservatory-apartment" or "music-room-apartment" or "makers-apartment"
            or "compact-maisonette" or "executive-apartment" or "family-duplex" or "sky-library-apartment" => new(RoomActivityPolicy.Household, RoomVacancyPolicy.Lease),
        "condo" or "starter-condo" or "one-bedroom-condo" or "compact-family-condo"
            or "split-bedroom-condo" or "book-nook-condo" or "family-condo" or "home-gym-condo"
            or "courtyard-condo" or "chefs-kitchen-condo" or "multigenerational-condo" or "tower-townhouse"
            or "gallery-residence" or "winter-garden-residence" or "grand-family-residence" or "salon-duplex"
            or "sky-penthouse" => new(RoomActivityPolicy.Household, RoomVacancyPolicy.Ownership),
        _ when HotelCatalog.Find(definitionId)?.IsService == true => new(RoomActivityPolicy.ServiceOnly),
        _ when definitionId == "hotel-room" || HotelCatalog.Find(definitionId) != null => new(RoomActivityPolicy.Hotel, RoomVacancyPolicy.HotelInventory),
        "rice-bowl-counter" or "sandwich-deli" or "noodle-bar" or "burger-grill"
        or "dumpling-kitchen" or "taco-counter" or "family-diner" or "pizza-kitchen"
        or "curry-house" or "pasta-trattoria" or "tower-canteen" or "conveyor-sushi"
        or "korean-barbecue" or "hot-pot-restaurant" or "levantine-mezze-house" or "garden-bistro"
        or "seafood-grill" or "steakhouse" or "skyline-brasserie" or "chefs-tasting-room"
        or "espresso-kiosk" or "juice-and-smoothie-bar" or "bubble-tea-shop" or "matcha-stand"
        or "breakfast-cafe" or "neighbourhood-coffee-shop" or "pour-over-coffee-house" or "afternoon-tea-lounge"
        or "crepe-cafe" or "gelato-parlour" or "patisserie-cafe" or "parfait-and-dessert-lounge" => new(RoomActivityPolicy.Counter),
        "shop" or "cafe"
            or "supermarket" or "household-essentials" or "discount-variety" or "bakery-shop"
            or "clothing-store" or "shoe-store" or "childrens-clothing" or "bags-luggage"
            or "cosmetics" or "bath-body" or "home-textiles" or "kitchenware"
            or "furniture-showroom" or "plant-shop" or "bookshop" or "stationery"
            or "art-craft" or "toy-shop" or "electronics" or "mobile-accessories"
            or "video-games" or "sporting-goods" or "computer-store" or "souvenir-shop"
            or "florist" or "pet-supplies" or "music-records" or "jewelry-store"
            or "watch-boutique" or "designer-fashion" or "gourmet-gifts" => new(RoomActivityPolicy.Counter),
        "cinema" or "event-hall" => new(RoomActivityPolicy.Audience, BusyPercent: 60, RetainPercent: 45),
        _ when LeisureCatalog.IsVenue(definitionId) => new(RoomActivityPolicy.Leisure),
        _ when DecorCatalog.IsRoom(definitionId) => new(RoomActivityPolicy.Audience),
        "parking" => new(RoomActivityPolicy.Parking, BusyPercent: 80, RetainPercent: 65),
        "atrium" or "lobby" => new(RoomActivityPolicy.Circulation),
        // A terminal admits up to four travellers per batch.
        "subway" or "dock" => new(RoomActivityPolicy.Circulation, BusyFlow: 3, RetainFlow: 2),
        _ when ServiceCatalog.Find(definitionId) is { } service =>
            new(service.IsOperations ? RoomActivityPolicy.Dispatch : RoomActivityPolicy.PublicService),
        _ when UtilityCatalog.IsRoom(definitionId) => new(RoomActivityPolicy.Plant, BusyPercent: 80, RetainPercent: 65),
        "utility-room" => new(RoomActivityPolicy.Plant, BusyPercent: 80, RetainPercent: 65),
        "public-restroom" => new(RoomActivityPolicy.Restroom),
        "billboard" => new(RoomActivityPolicy.ServiceOnly),
        _ => throw new ArgumentOutOfRangeException(nameof(definitionId), definitionId, "Missing room visual profile.")
    };

    public RoomVisualState ResolveActivity(int visitors, int staff, int capacity, int waiting,
        int workload, int workCapacity, bool wasBusy)
    {
        // A booked seat, waiting guest or member of staff is not a paid participant.
        // Match live admissions exactly, even just after a whole audience has left.
        if (Activity == RoomActivityPolicy.Leisure)
            return visitors == 0 ? RoomVisualState.Quiet
                : capacity > 0 && 3L * visitors >= 2L * capacity ? RoomVisualState.Busy : RoomVisualState.SomePeople;
        if (Activity == RoomActivityPolicy.PublicService)
            return visitors == 0 ? RoomVisualState.Quiet
                : visitors >= capacity || waiting > 0 ? RoomVisualState.Busy : RoomVisualState.SomePeople;
        int threshold = wasBusy ? RetainPercent : BusyPercent;
        static bool AtThreshold(int count, int limit, int percent)
            => limit > 0 && count > 0 && count * 100L >= limit * (long)percent;
        bool busy = Activity switch
        {
            RoomActivityPolicy.Hotel or RoomActivityPolicy.ServiceOnly => false,
            RoomActivityPolicy.Household or RoomActivityPolicy.Restroom => capacity > 1 && visitors >= capacity,
            RoomActivityPolicy.Circulation => visitors + staff >= (wasBusy ? RetainFlow : BusyFlow),
            RoomActivityPolicy.Plant or RoomActivityPolicy.Dispatch or RoomActivityPolicy.Parking =>
                AtThreshold(workload, workCapacity, threshold),
            RoomActivityPolicy.Counter => waiting >= (wasBusy ? 1 : 2)
                || capacity > 1 && AtThreshold(visitors, capacity, threshold),
            _ => capacity > 1 && AtThreshold(visitors, capacity, threshold)
        };
        if (busy) return RoomVisualState.Busy;
        if (visitors + staff > 0) return RoomVisualState.SomePeople;
        return workload > 0 || waiting > 0 ? RoomVisualState.Active : RoomVisualState.Quiet;
    }
}

/// <summary>Door arrivals only. Physical service crews are counted separately from guests and members.</summary>
public readonly record struct RoomActivityView(long RoomId, string State, int Present, int Capacity, int StaffInside);

/// <summary>
/// Immutable view of one room. Capacity counts visitors, never abstract staff allocations.
/// A zero capacity means no supported ratio. Physical workers belong to their current job site.
/// </summary>
public sealed record RoomPresentation(RoomInstance Room, RoomVisualProfile Profile, RoomVisualState State,
    string Assignment, string ClosureReason, bool Powered, int Capacity, int StaffInside,
    IReadOnlyList<PersonState> Occupants, IReadOnlyList<PersonState> WaitingOutside,
    int Workload, int WorkCapacity, ServiceTask? Service, HotelReadiness? Hotel)
{
    public int Inside => Occupants.Count;
    public int VisitorsInside => Inside - StaffInside;
    public int OutsideQueue => WaitingOutside.Count;
    internal int PassingVisitors { get; init; }
    internal int PassingStaff { get; init; }
    internal bool Fitting { get; init; }
    internal bool Unassigned { get; init; }

    // The inspector can describe a queue or a busy pump. Sprite occupancy and
    // the live tower report always use the same physical people at the door.
    public RoomActivityView LiveActivity
    {
        get
        {
            int present = VisitorsInside - PassingVisitors;
            string state = State switch
            {
                RoomVisualState.Construction => "construction",
                _ when Fitting => "construction",
                RoomVisualState.Cleaning => "cleaning",
                _ when Service is { Status: ServiceTaskStatus.InProgress,
                    Kind: ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance } => "cleaning",
                RoomVisualState.Vacant => "vacant",
                _ when Unassigned => "vacant",
                RoomVisualState.Closed or RoomVisualState.Maintenance or RoomVisualState.Dirty => "closed",
                _ when !Powered => "closed",
                _ when Capacity > 0 && 4L * present >= 3L * Capacity => "busy",
                _ when present > 0 => "some",
                _ => "quiet"
            };
            return new(Room.Id, state, present, Capacity, StaffInside - PassingStaff);
        }
    }

    // Specialist art retains its own frames for housekeeping, equipment load
    // and circulation. Rooms without dedicated cleaning art use closed lights.
    // Installation precedes opening hours. Daycare occupancy follows the
    // children in the room even after their guardians leave for work.
    public RoomVisualState SpriteState => Fitting ? RoomVisualState.Construction
        : Room.DefinitionId == "daycare" && State is RoomVisualState.Busy or RoomVisualState.SomePeople ? State
        : Profile.Activity is RoomActivityPolicy.Plant
        or RoomActivityPolicy.Dispatch or RoomActivityPolicy.Circulation or RoomActivityPolicy.Parking
        || State is RoomVisualState.Dirty or RoomVisualState.Maintenance or RoomVisualState.Reserved
        ? State : LiveActivity.State switch
        {
            "construction" => RoomVisualState.Construction,
            "cleaning" when Hotel != null => RoomVisualState.Cleaning,
            "cleaning" or "closed" => RoomVisualState.Closed,
            "vacant" => RoomVisualState.Vacant,
            "busy" => RoomVisualState.Busy,
            "some" => RoomVisualState.SomePeople,
            _ => RoomVisualState.Quiet
        };
    public string Label => State switch
    {
        RoomVisualState.SomePeople when UtilityCatalog.IsRoom(Room.DefinitionId) => "Moderate load",
        RoomVisualState.SomePeople => "Some people",
        RoomVisualState.Vacant when Profile.Vacancy == RoomVacancyPolicy.Ownership => "For sale",
        RoomVisualState.Vacant when Profile.Activity == RoomActivityPolicy.Household => "For rent",
        RoomVisualState.Dirty => "Awaiting cleaning",
        RoomVisualState.Cleaning when Service?.Status != ServiceTaskStatus.InProgress => "Cleaning assigned",
        RoomVisualState.Maintenance when Service?.Status != ServiceTaskStatus.InProgress => "Repair assigned",
        RoomVisualState.Active when OutsideQueue > 0 => "Queue",
        _ => State.ToString()
    };
}
