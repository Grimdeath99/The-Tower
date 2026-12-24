using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed record PrestigeHotelDay(string[] Issues, long[] CompletedStays, long[] VipStays, string[] Summary)
{
    public PrestigeHotelMetrics? Metrics { get; init; }

    public void Validate()
    {
        static bool Invalid(long[]? ids) => ids == null || ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length;
        if (Issues == null || Summary == null || Metrics == null || Invalid(CompletedStays) || Invalid(VipStays) ||
            VipStays.Except(CompletedStays).Any()) throw new SaveValidationException("Invalid hotel daily evidence.");
        var check = Metrics.Report(CompletedStays, VipStays);
        if (!Issues.SequenceEqual(check.Issues) || !Summary.SequenceEqual(check.Summary))
            throw new SaveValidationException("Hotel evidence and recorded results disagree.");
    }
}

public sealed record PrestigeHotelMetrics(int Sold, int Rooms, int Ready, int Arrivals, int OnTime, int Due,
    decimal RevenueMinor, decimal DirectMinor, decimal ShareMinor, int Minutes, int[] Missing)
{
    internal PrestigeHotelDay Report(long[] stays, long[] vip)
    {
        static bool InvalidMoney(decimal cost) => cost is < 0 or > long.MaxValue || cost != decimal.Truncate(cost);
        if (Sold < 0 || Sold > Rooms || Ready < 0 || Ready > Arrivals || OnTime < 0 || OnTime > Due ||
            InvalidMoney(RevenueMinor) || InvalidMoney(DirectMinor) || InvalidMoney(ShareMinor) ||
            Minutes is < 0 or > 1440 || Missing == null || Missing.Length != GameSession.HotelCoverage.Length ||
            Missing.Any(m => m < 0 || m > Minutes))
            throw new SaveValidationException("Invalid hotel counts, costs or shift coverage.");
        var issues = new List<string>();
        var summary = new List<string>();
        void Check(string name, int count, int total, int threshold)
        {
            string row = $"{name} {count}/{total} (need {threshold}%)";
            summary.Add(row);
            if (total == 0 || 100L * count < (long)total * threshold) issues.Add(row);
        }
        Check("Hotel occupancy", Sold, Rooms, 70);
        Check("Ready at check-in", Ready, Arrivals, 99);
        Check("Timely requests", OnTime, Due, 95);
        decimal net = RevenueMinor - DirectMinor - ShareMinor;
        summary.Add(FormattableString.Invariant($"Hotel result {net / 100m:N2} (direct {DirectMinor / 100m:N2}, shared {ShareMinor / 100m:N2})"));
        if (net <= 0) issues.Add("Hotel operating result must be positive");
        if (Minutes != 1440) issues.Add($"Service coverage sampled {Minutes}/1440 minutes");
        for (int i = 0; i < Missing.Length; ++i)
            if (Missing[i] > 0) issues.Add($"{GameSession.HotelCoverage[i]} missing {Missing[i]} min");
        summary.Add($"Service coverage {Minutes}/1440 min, {Missing.Count(m => m > 0)} gaps");
        return new([.. issues], stays, vip, [.. summary]) { Metrics = this };
    }
}
public sealed record HotelPromise(long Id, long DueTick, bool Delivered = false);

// Keep promises independently of the bounded booking and work histories. An
// unresolved promise is still due if a room, order or worker disappears.
public sealed class PrestigeHotelState
{
    public SortedSet<long> Inventory { get; set; } = [];
    public SortedSet<long> Department { get; set; } = [];
    public SortedSet<long> Shared { get; set; } = [];
    public SortedSet<long> Completed { get; set; } = [];
    public SortedSet<long> Vip { get; set; } = [];
    public SortedSet<long> VipBookings { get; set; } = [];
    public SortedDictionary<long, int> GuestScores { get; set; } = [];
    public List<HotelPromise> Arrivals { get; set; } = [];
    public List<HotelPromise> Orders { get; set; } = [];
    public List<HotelPromise> Cleaning { get; set; } = [];
    public int Refused { get; set; }
    public int Observations { get; set; }
    public int[] MissedMinutes { get; set; } = new int[GameSession.HotelCoverage.Length];

    public PrestigeHotelState Copy() => new()
    {
        Inventory = [.. Inventory], Department = [.. Department], Shared = [.. Shared],
        Completed = [.. Completed], Vip = [.. Vip], VipBookings = [.. VipBookings],
        GuestScores = new(GuestScores),
        Arrivals = [.. Arrivals], Orders = [.. Orders], Cleaning = [.. Cleaning],
        Refused = Refused, Observations = Observations, MissedMinutes = [.. MissedMinutes]
    };

    public void Validate()
    {
        static bool Invalid(SortedSet<long>? ids) => ids is null || ids.Min < 0 || ids.Contains(0);
        static bool BadTickets(List<HotelPromise>? items) => items == null ||
            items.Any(p => p == null || p.Id <= 0 || p.DueTick < 0);
        if (Invalid(Department) || Invalid(Shared) || Invalid(Inventory) || !Inventory.IsSubsetOf(Department) ||
            Department.Overlaps(Shared) || Invalid(Completed) || Invalid(Vip) || Invalid(VipBookings) ||
            !Vip.IsSubsetOf(Completed) || VipBookings.Overlaps(Completed) || Refused < 0 ||
            GuestScores == null || GuestScores.Any(kv => kv.Key <= 0 || kv.Value is < 0 or > 100) ||
            Observations is < 0 or > 1440 || MissedMinutes == null || MissedMinutes.Length != GameSession.HotelCoverage.Length ||
            MissedMinutes.Any(n => n < 0 || n > Observations) ||
            BadTickets(Arrivals) || BadTickets(Orders) || BadTickets(Cleaning) ||
            Arrivals.DistinctBy(p => p.Id).Count() != Arrivals.Count || Orders.DistinctBy(p => p.Id).Count() != Orders.Count)
            throw new SaveValidationException("Invalid hotel coverage, booking or due-work evidence.");
    }
}

public sealed partial class GameSession
{
    private PrestigeHotelState _prestigeHotel = new();

    // A meal or shop visit updates a person's general satisfaction to that
    // merchant's score. Retain the checked-in lodging rating separately.
    private int HotelPrestigeRating(PersonState person) =>
        _prestigeHotel.GuestScores.GetValueOrDefault(person.Id, person.Satisfaction);

    private enum HotelCheck
    {
        Premium, Signature, Reception, Concierge, Pantry, FineDining, Spa,
        Lounge, ServiceLift, Housekeeping, Quiet, Utilities, Access
    }

    internal static readonly string[] HotelCoverage =
    [
        "Premium rooms (Deluxe, Panorama or Executive Club)", "Signature suite (Presidential or Sky)",
        "Upgraded reception (3 staff)", "24-hour concierge", "24-hour room service pantry",
        "Fine dining (Steakhouse, Skyline Brasserie or Chef’s Tasting Room)", "Spa Suite",
        "Executive Club Lounge", "Operating service lift", "Hotel housekeeping and staff routes",
        "Quiet hotel rooms (under 8 noise points)", "Hotel power and water", "Two-way hotel access"
    ];

    private static bool IsSignatureRoom(string? id) => id is "hotel-presidential-suite" or HotelCatalog.Sky;
    private static bool FineDining(string id) => id is "steakhouse" or "skyline-brasserie" or "chefs-tasting-room";

    // Sample at the end of each minute. Service and readiness run
    // on the simulation clock, independently of display speed or selected wing.
    private void TickPrestigeHotel()
    {
        if ((Tick + ClockOriginSeconds) % 60 != 59) return;
        var h = _prestigeHotel;
        // The dashboard shows actual lodging costs and stays even before the
        // final permit. A delayed billing batch cannot extend a day's shifts.
        if (h.Observations == 1440 || h.Department.Count == 0 &&
            !World.Rooms.Any(r => r.DefinitionId == "hotel-room" || HotelCatalog.Find(r.DefinitionId) != null)) return;
        var failed = HotelChecks(h);
        h.Observations++;
        foreach (var check in failed) h.MissedMinutes[(int)check]++;
    }

    public string[] LiveHotelIssues() => HotelChecks(null).Select(check => HotelCoverage[(int)check]).ToArray();

    private IEnumerable<HotelCheck> HotelChecks(PrestigeHotelState? evidence)
    {
        bool premium = false, signature = false, spa = false;
        bool reception = false, concierge = false, lounge = false;
        bool restaurant = false, diningHours = false, restaurantReady = false, quiet = true, supplied = true, access = true;
        var depots = new List<RoomInstance>();
        var pantries = new List<RoomInstance>();
        var rooms = new List<RoomInstance>();
        foreach (var room in World.Rooms)
        {
            string id = room.DefinitionId;
            if (!_operations.TryGetValue(room.Id, out var op)) continue;
            bool hotel = id == "hotel-room" || HotelCatalog.Find(id) != null;
            if (hotel) evidence?.Department.Add(room.Id);
            else if (UtilityCatalog.Find(id) != null || ServiceCatalog.Find(id)?.IsOperations == true)
                evidence?.Shared.Add(room.Id);
            if (FineDining(id))
            {
                var rule = Rules.For(id)!;
                bool hours = Hour >= rule.OpenHour && Hour < rule.CloseHour;
                diningHours |= hours;
                if (Ready(room, op, rule, hours: false) && !op.Dirty)
                {
                    restaurant = true;
                    restaurantReady |= hours;
                }
                continue;
            }
            if (!hotel || !op.Open) continue;
            bool hasSupply = HasUtilities(room.Id);
            if (!hasSupply) supplied = false;
            if (Rules.For(id)?.Model == "Hotel")
            {
                // Include unsold and cleaning units, even if closed later today.
                evidence?.Inventory.Add(room.Id);
                rooms.Add(room);
                if (!HotelPath(room, HotelCatalog.Find(id)?.StepFree == true)) access = false;
                if (AssessNeighborhood(room, "Hotel").Noise.Points >= 8) quiet = false;
                if (!hasSupply || op.Condition < 30) continue;
                if (id is "hotel-deluxe-king" or "hotel-panorama-king" or "hotel-executive-club-room") premium = true;
                if (IsSignatureRoom(id)) signature = true;
                if (id == "hotel-spa-suite") spa = true;
                continue;
            }
            bool staffed = HotelFacilityReady(room.Id);
            switch (id)
            {
                case "hotel-reception": reception |= staffed && op.Staff >= 3; break;
                case "hotel-concierge": concierge |= staffed; break;
                case "hotel-pantry":
                    if (staffed && DepotOnShift(room.Id)) pantries.Add(room);
                    break;
                case "hotel-lounge": lounge |= staffed; break;
                case "hotel-housekeeping":
                    if (staffed && DepotOnShift(room.Id)) depots.Add(room);
                    break;
            }
        }
        if (!premium) yield return HotelCheck.Premium;
        if (!signature) yield return HotelCheck.Signature;
        if (!reception) yield return HotelCheck.Reception;
        if (!concierge) yield return HotelCheck.Concierge;
        if (!ServesEveryRoom(pantries)) yield return HotelCheck.Pantry;
        if (!restaurant || diningHours && !restaurantReady) yield return HotelCheck.FineDining;
        if (!spa) yield return HotelCheck.Spa;
        if (!lounge) yield return HotelCheck.Lounge;
        if (!Transport.Banks.Any(b => b.Definition.ServiceOnly && !b.IsOutOfService && b.AvailableCarCount > 0 &&
            b.Definition.Stops.Any(f => rooms.Any(r => r.Floor == f)))) yield return HotelCheck.ServiceLift;
        if (!ServesEveryRoom(depots)) yield return HotelCheck.Housekeeping;
        if (!quiet) yield return HotelCheck.Quiet;
        if (!supplied) yield return HotelCheck.Utilities;
        if (!access) yield return HotelCheck.Access;

        bool ServesEveryRoom(List<RoomInstance> stations) => stations.Count > 0 &&
            rooms.All(r => stations.Any(d => HotelBenefitRoute(r, d, "hotel-pantry", false)));
    }

    private void ExpectHotelArrival(HotelBooking booking)
    {
        _prestigeHotel.Arrivals.Add(new(booking.Id, Math.Max(booking.ReservedAt, HotelClock(FirstNight(booking), 14))));
        if (World.Rank >= 6 && IsSignatureRoom(Room(booking.RoomId)?.DefinitionId)) _prestigeHotel.VipBookings.Add(booking.Id);
    }

    private void ReadyForArrival(HotelBooking booking)
    {
        var arrivals = _prestigeHotel.Arrivals;
        int i = arrivals.FindIndex(p => p.Id == booking.Id);
        if (i >= 0 && Tick <= arrivals[i].DueTick) arrivals[i] = arrivals[i] with { Delivered = true };
    }

    private void ExpectHotelCleaning(long roomId)
    {
        if (_prestigeHotel.Cleaning.Any(p => p.Id == roomId && !p.Delivered)) return;
        // A checkout at 11:00 is due by the advertised 14:00 arrival time.
        _prestigeHotel.Cleaning.Add(new(roomId, Tick + 3 * 3600));
    }

    private void HotelCleaningDelivered(long roomId)
    {
        var jobs = _prestigeHotel.Cleaning;
        int i = jobs.FindIndex(p => p.Id == roomId && !p.Delivered);
        if (i >= 0 && Tick <= jobs[i].DueTick) jobs[i] = jobs[i] with { Delivered = true };
    }

    private void RecordHotelDeparture(HotelBooking booking)
    {
        var h = _prestigeHotel;
        bool vip = h.VipBookings.Remove(booking.Id);
        ExpectHotelCleaning(booking.RoomId);
        var guests = booking.Members.Select(id => _people.GetValueOrDefault(id)).OfType<PersonState>().ToArray();
        foreach (var guest in guests) RecordPrestigeRating(guest);
        if (Tick < booking.CheckoutAt || !h.Completed.Add(booking.Id)) return;
        if (!vip || !IsSignatureRoom(Room(booking.RoomId)?.DefinitionId) ||
            guests.Length != booking.PartySize || guests.Average(HotelPrestigeRating) < 95 ||
            _hotelOrders.Values.Any(o => o.BookingId == booking.Id && o.Status != "Completed")) return;
        h.Vip.Add(booking.Id);
    }

    private PrestigeHotelDay ClosePrestigeHotel(int day)
    {
        var h = _prestigeHotel;
        var night = _hotelNights.LastOrDefault(n => n.Day == day);
        int rooms = Math.Max(h.Inventory.Count, night?.Rooms ?? 0);
        int sold = night?.Sold ?? 0;
        int ready = h.Arrivals.Count(p => p.DueTick <= Tick && p.Delivered);
        int arrivals = h.Arrivals.RemoveAll(p => p.DueTick <= Tick);
        int onTime = h.Cleaning.Count(p => p.DueTick <= Tick && p.Delivered) +
            h.Orders.Count(p => p.DueTick <= Tick &&
                _hotelOrders.GetValueOrDefault(p.Id) is { Status: "Completed" } o && o.FinishedAt <= p.DueTick);
        int due = h.Refused + h.Cleaning.RemoveAll(p => p.DueTick <= Tick) + h.Orders.RemoveAll(p => p.DueTick <= Tick);

        // Recognize prepaid nights once as earned, then charge the department's
        // actual operating costs plus its room-count share of common services.
        decimal direct = 0, shared = 0;
        foreach (var line in FinanceTransactions(day))
        {
            if (FinanceClassification.Classify(line.Category, line.AmountMinor) != FinancialFlowKind.OperatingExpense) continue;
            if (line.EntityId is long id && h.Department.Contains(id)) direct -= line.AmountMinor;
            else if (line.EntityId == null || h.Shared.Contains(line.EntityId.Value) ||
                line.Category is "Operations.Electricity" or "Operations.UtilitySupply") shared -= line.AmountMinor;
        }
        decimal share = decimal.Ceiling(shared * h.Department.Count / Math.Max(1, Math.Max(_operations.Count, h.Department.Count)));
        decimal revenue = (night?.EarnedMinor ?? 0m) + (night?.AncillaryMinor ?? 0m);
        var metrics = new PrestigeHotelMetrics(sold, rooms, ready, arrivals, onTime, due, revenue, direct, share,
            h.Observations, h.MissedMinutes);
        foreach (var id in h.GuestScores.Keys.Where(id => BookingForPerson(id)?.Status != HotelBookingStatus.CheckedIn).ToArray())
            h.GuestScores.Remove(id);
        _prestigeHotel = new() { VipBookings = h.VipBookings, Arrivals = h.Arrivals, Orders = h.Orders,
            Cleaning = h.Cleaning, GuestScores = h.GuestScores };
        return metrics.Report([.. h.Completed], [.. h.Vip]);
    }
}
