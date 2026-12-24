using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record PrestigeEventDay(long[] VisitorIds, string[] Markets, long[] EventIds, string[] Types, string[] Summary)
{
    public void Validate(int day, string[] allowedMarkets)
    {
        if (day < 1 || VisitorIds == null || Markets == null || EventIds == null || Types == null ||
            Summary == null || Summary.Any(string.IsNullOrWhiteSpace) ||
            VisitorIds.Length != Markets.Length || VisitorIds.Length > 312 ||
            VisitorIds.Distinct().Count() != VisitorIds.Length || VisitorIds.Any(id => id <= 0) ||
            Markets.Any(m => !allowedMarkets.Contains(m)) || EventIds.Length != Types.Length ||
            EventIds.Length > 3 || Types.Distinct().Count() != Types.Length ||
            VisitorIds.Length < 50 * EventIds.Length)
            throw new SaveValidationException("Invalid visitor or event totals.");
        for (int i = 0; i < EventIds.Length; i++)
            if (EventIds[i] != ShowcaseProgram.Key(day, Types[i]))
                throw new SaveValidationException("An international event belongs to another day.");
    }
}

public sealed record LandmarkProgram(long RoomId, long Start, int Completed);
public sealed record ShowcaseBooking(long PersonId, string Market, bool Elite, int Session,
    int Requests = 0, int Reached = 0, bool InFlight = false, int? Rating = null);

public sealed class ShowcaseProgram
{
    public long Day { get; init; }
    public long RoomId { get; init; }
    public string Kind { get; init; } = "";
    public long End { get; init; }
    public int RefusedTrips { get; set; }
    public string Cancellation { get; set; } = "";
    public SortedDictionary<long, ShowcaseBooking> Bookings { get; set; } = new();

    // One contract per type per calendar day across the whole site. Changing
    // venues or dropping an old daily report never frees up a previous ID.
    internal static long Key(long day, string type) => checked(day * 10 + (type switch
    {
        "conference" => 1, "cultural" => 2, "observation" => 3,
        _ => throw new SaveValidationException("Unknown showcase type.")
    }));
    internal long Id => Key(Day, Kind);
    internal int Journeys => RefusedTrips + Bookings.Values.Sum(b => b.Requests);
    internal int Reached => Bookings.Values.Sum(b => b.Reached);
    internal int Served => Bookings.Values.Count(b => b.Rating.HasValue);
    internal int Score => Bookings.Values.Sum(b => b.Rating ?? 0);
    internal bool Delivered => Cancellation.Length == 0 && Bookings.Values.Where(b => b.Rating.HasValue)
        .Select(b => b.Session).Distinct().Count() == (Kind == "conference" ? 4 : 1);
    internal bool Qualifies => Delivered && Served >= 50 && Score >= 90 * Served && Journeys >= Served && 100L * Reached >= 98L * Journeys;

    internal ShowcaseProgram Copy()
    {
        var copy = (ShowcaseProgram)MemberwiseClone();
        copy.Bookings = new(Bookings);
        return copy;
    }

    internal string Status(long tick)
    {
        string result = Cancellation.Length != 0 ? Cancellation : tick < End ? "running" :
            !Delivered ? "program incomplete" : Qualifies ? "qualified" : "below target";
        string rating = Served > 0 ? $"{Score / (double)Served:0.#}%" : "no ratings";
        return $"#{Id} {Kind} · {result} · {Served}/50 served · {rating} · {Reached}/{Journeys} trips";
    }
}

public sealed class PrestigeEventState
{
    public bool Enabled { get; set; }
    public SortedDictionary<long, LandmarkProgram> Landmarks { get; set; } = new();
    public List<ShowcaseProgram> Programs { get; set; } = [];

    public PrestigeEventState Copy() => new()
    {
        Enabled = Enabled, Landmarks = new(Landmarks), Programs = Programs.Select(p => p.Copy()).ToList()
    };

    public void Validate()
    {
        if (Landmarks == null || Landmarks.Any(pair => pair.Value is not { Start: >= 0, Completed: >= 1 and <= 8 }
            || pair.Key <= 0 || pair.Value.RoomId != pair.Key) || Programs == null || Programs.Count > 3)
            throw new SaveValidationException("Invalid landmark or showcase history.");
        var people = new HashSet<long>();
        var kinds = new HashSet<string>();
        foreach (var p in Programs)
        {
            if (p == null || p.Day <= 0 || p.Day > long.MaxValue / 86400 || p.RoomId <= 0 || p.End < 0 ||
                p.Kind is not ("conference" or "cultural" or "observation") || !kinds.Add(p.Kind) ||
                p.RefusedTrips is < 0 or > 1000
                || p.Cancellation == null || p.Bookings == null || p.Bookings.Count > 104)
                throw new SaveValidationException("Invalid international contract.");
            foreach (var (id, b) in p.Bookings)
                if (b == null || b.PersonId != id || id <= 0 || !people.Add(id) || b.Rating is < 0 or > 100 ||
                    b.Requests is < 1 or > 86400 || b.Reached < 0 || b.Reached > b.Requests - (b.InFlight ? 1 : 0) ||
                    b.Rating.HasValue && b.Reached == 0 ||
                    b.Session < 1 || b.Session > (p.Kind == "conference" ? 4 : 1) ||
                    !GameSession.AllMarkets.Contains(b.Market))
                    throw new SaveValidationException("Invalid international ticket.");
        }
    }
}

public sealed partial class GameSession
{
    private PrestigeEventState _prestigeEvents = new();

    // Group cities from the location catalogue by their domestic market.
    internal static readonly string[] AllMarkets = ["Japan", "Korea", "UAE", "USA", "China"];
    private string? HomeMarket => LocationId switch
    {
        "tokyo" or "osaka" => "Japan", "seoul" => "Korea", "dubai" or "abu-dhabi" => "UAE",
        "new-york" or "las-vegas" or "san-francisco" or "chicago" or "hawaii" => "USA",
        "beijing" or "shanghai" or "hong-kong" => "China", _ => null
    };
    public string[] InternationalMarkets() => AllMarkets.Where(m => m != HomeMarket).ToArray();
    private int ShowcaseRank => Sandbox ? World.Rank : EarnedRank;
    public bool ShowcasesEnabled => _prestigeEvents.Enabled;

    private void ValidateShowcases()
    {
        var markets = InternationalMarkets();
        var state = _prestigeEvents;
        var archived = _prestige.Days.SelectMany(d => d.Events.VisitorIds).ToHashSet();
        Require(archived.All(id => id < _nextPersonId) && (!state.Enabled && state.Programs.Count == 0 || ShowcaseRank >= 5),
            "Showcase evidence predates authorization or refers to a future person.");
        foreach (var proof in state.Landmarks.Values)
            Require(proof.Start <= Tick && Room(proof.RoomId)?.DefinitionId is "observation-deck" or "event-hall",
                "Unknown landmark program.");
        foreach (var program in state.Programs)
        {
            long start = (program.Day - 1) * 86400 - ClockOriginSeconds;
            bool cultural = program.Kind == "cultural";
            string definition = program.Kind switch { "conference" => "event-hall", "cultural" => "multiplex-cinema", _ => "observation-deck" };
            Require(program.Day > _billing.LastSettledDay && program.Day <= Day &&
                Tick >= start + (cultural ? 705 : 480) * 60 &&
                (cultural ? program.End - start is >= 48900 and <= 51900 : program.End == start + 72000) &&
                (Room(program.RoomId)?.DefinitionId == definition || program.Cancellation.Length != 0 || Tick >= program.End),
                "Showcase venue or calendar does not match the contract.");
            int issued = 0;
            foreach (var b in program.Bookings.Values)
            {
                Require(b.PersonId < _nextPersonId && !archived.Contains(b.PersonId) &&
                    b.Market == markets[(int)((program.Id + issued) % markets.Length)] &&
                    b.Elite == (issued >= 80) && (!b.Elite || ShowcaseRank >= 7) &&
                    b.InFlight == _prestige.Active.ContainsKey(b.PersonId), "Invalid delegate identity, origin or trip.");
                issued++;
            }
        }
    }

    private void StopShowcase(long roomId)
    {
        foreach (var p in _prestigeEvents.Programs)
            if (p.RoomId == roomId && Tick < p.End) p.Cancellation = "venue closed";
    }

    public CommandResult SetShowcases(bool enabled)
    {
        if (enabled && ShowcaseRank < 5) return new(false, "Earn Landmark before accepting showcase contracts.");
        _prestigeEvents.Enabled = enabled;
        if (!enabled)
            foreach (var p in _prestigeEvents.Programs.Where(p => Tick < p.End)) p.Cancellation = "cancelled";
        return new(true, enabled ? "Daily contracts enabled. Keep the venues open for the full program." :
            "Contracts stopped. Existing guests keep their tickets. Cancelled programs cannot earn credit.");
    }

    public string[] LandmarkIssues()
    {
        if (_prestigeEvents.Landmarks.Values.Any(p => p.Completed == 8 && LandmarkOperational(p.RoomId))) return [];
        var best = _prestigeEvents.Landmarks.Values.Where(p => LandmarkOperational(p.RoomId))
            .Select(p => p.Completed).DefaultIfEmpty().Max();
        return [$"Finish 8 paid Observation Deck visits in one day or 8 paid admissions through one scheduled Event Hall program ({best}/8). Keep the venue operational."];
    }

    // Posted hours may have ended by midnight. Check the manager switch,
    // staffing, both routes, utility supply and actual condition independently.
    private bool LandmarkOperational(long id) =>
        Room(id) is { DefinitionId: "event-hall" or "observation-deck" } room &&
        Entrance is { } door && !FittingVenue(id) && _operations.TryGetValue(id, out var op) &&
        Ready(room, op, Rules.For(room.DefinitionId)!, false) && !op.Dirty &&
        Transport.CanReach(room.Floor, room.X, door.Floor, door.X);

    private void LandmarkCompletion(long room, long start)
    {
        if (EarnedRank != 4 || !LandmarkOperational(room)) return;
        var log = _prestigeEvents.Landmarks;
        if (log.TryGetValue(room, out var prior) && prior.Completed == 8) return;
        int count = prior?.Start == start ? prior.Completed + 1 : 1;
        log[room] = new(room, start, count);
        if (count == 8) Notice($"Landmark objective met in room {room}. Keep it operational through settlement.");
    }

    public string[] EventGuide()
    {
        string fee = $"{Rules.EventPreparationCostMinor / 100m:N0}";
        return [
            $"Origin groups · {string.Join(", ", InternationalMarkets())}",
            $"Daily contracts · {(ShowcasesEnabled ? "on" : "off")} · At 08:00 one Observation Deck runs tours and one free Event Hall hosts four sessions (${fee} preparation).",
            "At 11:45 one Cinema offers an international cultural screening. Keep access, staff, seating and power available.",
            "Per program · 50 attendees, 90% satisfaction, 98% of requested trips and full delivery. Toggling off cancels active contracts.",
            .. _prestigeEvents.Programs.Select(p => p.Status(Tick)),
            .. (ShowcaseRank >= 7 ? new[] { $"Elite allocations · up to 24 extra bookings per program · {_prestigeEvents.Programs.Sum(p => p.Bookings.Values.Count(b => b.Elite))} booked" } : [])
        ];
    }

    private void TickPrestigeEvents()
    {
        if (Tick % 60 != 0 || !ShowcasesEnabled || ShowcaseRank < 5) return;
        if (Hour == 8 && Minute == 0)
        {
            StartShowcase("observation", "observation-deck");
            StartShowcase("conference", "event-hall");
        }
        if (Hour == 11 && Minute == 45) StartShowcase("cultural", "multiplex-cinema");
        foreach (var p in _prestigeEvents.Programs)
        {
            if (Tick >= p.End || p.Cancellation.Length != 0) continue;
            if (Room(p.RoomId) is not { } room || !_operations.TryGetValue(p.RoomId, out var op) || !op.Open)
            {
                p.Cancellation = "venue closed";
                continue;
            }
            switch (p.Kind)
            {
                case "conference":
                    if (Minute != 0 || Hour is not (8 or 11 or 14 or 17)) break;
                    if (op.EventPrepared || VenueBlock(room.Id) != null)
                    {
                        p.Cancellation = "missed conference session";
                        break;
                    }
                    BookDelegates(p, room, ShowcaseRank >= 7 ? 24 : 21);
                    break;
                case "cultural":
                    if (p.End - Tick > 100 * 60) BookDelegates(p, room, 5);
                    break;
                case "observation":
                    if (Hour < 19) BookDelegates(p, room, 1);
                    break;
            }
        }
    }

    private void StartShowcase(string kind, string definition)
    {
        if (_prestigeEvents.Programs.Any(p => p.Kind == kind)) return;
        foreach (var room in World.Rooms.Where(r => r.DefinitionId == definition).OrderBy(r => r.Id))
        {
            if (VenueBlock(room.Id) != null || _operations[room.Id].PriceMinor <= 0 || !AffordableForVisitor(room.Id))
                continue;
            if (kind == "conference")
            {
                if (_operations[room.Id].EventPrepared || ReservedCapacity(room.Id) != 0) continue;
                if (World.CashMinor < Rules.EventPreparationCostMinor ||
                    !Post(room.Id, -Rules.EventPreparationCostMinor, "Event.Preparation", "Prepared four international conference sessions.")) return;
            }
            long end = kind == "cultural" ? NextSession(World.Catalog.Get(definition).Leisure!, _leisure[room.Id],
                Tick + 1800) + 100 * 60 : Midnight(Tick) + 20 * 3600;
            _prestigeEvents.Programs.Add(new() { Day = Day, Kind = kind, RoomId = room.Id, End = end });
            return;
        }
    }

    private void BookDelegates(ShowcaseProgram p, RoomInstance room, int requests)
    {
        int limit = ShowcaseRank >= 7 ? 104 : 80;
        if (p.Bookings.Count >= limit || Entrance is not { } door || _operations[room.Id].PriceMinor <= 0) return;
        if (p.Kind == "cultural" && NextSession(World.Catalog.Get(room.DefinitionId).Leisure!, _leisure[room.Id], Tick + 1)
            != p.End - 100 * 60) return;
        int interest = DemandFor(room.Id).Score;
        var markets = InternationalMarkets();
        var rule = Rules.For(room.DefinitionId)!;
        for (int i = 0; i < requests && p.Bookings.Count < limit; i++)
        {
            long id = _nextPersonId;
            if (Preference(id, Tick + i, p.Kind) >= interest) continue;
            var market = markets[(int)((p.Id + p.Bookings.Count) % markets.Length)];
            bool conference = p.Kind == "conference";
            LeisureVisit? ticket = null;
            if (conference)
            {
                if (ReservedCapacity(room.Id) >= rule.Capacity || !AffordableForVisitor(room.Id)) break;
            }
            else if ((ticket = PlanVisit(id, door, door, room, Tick + 3 * 3600, out _)) == null) break;
            // Spawn may resolve the journey synchronously, including a rejected
            // destination. Associate its stable ID before the transport request.
            int session = conference ? 1 + (Hour - 8) / 3 : 1;
            p.Bookings.Add(id, new(id, market, p.Bookings.Count >= 80, session));
            if (Spawn(room, conference ? "Attendee" : "Tourist", conference ? rule.VisitSeconds : 0) != id)
            {
                p.Bookings.Remove(id);
                p.RefusedTrips++;
                break;
            }
            if (ticket != null) _visits.Add(id, ticket);
        }
    }

    private ShowcaseProgram? ProgramFor(long id)
    {
        foreach (var program in _prestigeEvents.Programs)
            if (program.Bookings.ContainsKey(id)) return program;
        return null;
    }

    private void StartShowcaseTrip(long id, int waited, int rides)
    {
        if (ProgramFor(id) is not { } p) return;
        var b = p.Bookings[id];
        p.Bookings[id] = b with { Requests = b.Requests + 1, InFlight = true };
    }

    private void FinishShowcaseTrip(long id, int waited, int rides, bool completed)
    {
        if (ProgramFor(id) is not { } p || !p.Bookings[id].InFlight) return;
        var b = p.Bookings[id];
        p.Bookings[id] = b with { Reached = b.Reached + (completed ? 1 : 0), InFlight = false };
    }

    // A ticket alone is not delivery. A paid visitor has to reach the venue
    // and finish the full duration before being dispatched back to the lobby.
    private void PrestigeDeparture(PersonState person)
    {
        bool complete = person.Activity == PersonActivity.Visiting && Tick >= person.ActionAt && !person.IsDisplaced;
        if (person.Role == "Attendee" && complete &&
            _wallets.TryGetValue(person.Id, out var wallet) && wallet.BalanceMinor < wallet.IssuedMinor)
            LandmarkCompletion(person.RoomId, person.CreatedAt);
        if (!complete || ProgramFor(person.Id) is not { } program || person.RoomId != program.RoomId) return;
        var b = program.Bookings[person.Id];
        if (b.Reached > 0 && b.Rating == null && Transport.JourneyFor(person.Id)?.State == JourneyState.Arrived)
            program.Bookings[person.Id] = b with { Rating = person.Satisfaction };
    }

    private PrestigeEventDay ClosePrestigeEvents(int day)
    {
        var programs = _prestigeEvents.Programs.Where(p => p.Day == day).ToArray();
        var served = programs.SelectMany(p => p.Bookings.Values).Where(b => b.Rating.HasValue).ToArray();
        var qualified = programs.Where(p => p.Qualifies && p.End <= Tick).ToArray();
        _prestigeEvents.Programs.Clear();
        foreach (var (id, proof) in _prestigeEvents.Landmarks.ToArray())
            if (proof.Completed < 8 || Room(id) == null) _prestigeEvents.Landmarks.Remove(id);
        return new(served.Select(b => b.PersonId).ToArray(), served.Select(b => b.Market).ToArray(),
            qualified.Select(p => p.Id).ToArray(), qualified.Select(p => p.Kind).ToArray(),
            programs.Select(p => p.Status(Tick)).ToArray());
    }
}
