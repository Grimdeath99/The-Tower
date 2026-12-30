using System.Collections.ObjectModel;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private PresentationIndex? _presentations;
    private long _presentationRevision;

    // Both the coordinator and the published view can reuse the most recent
    // layout. A power or access change must invalidate the affected copy.
    private void InvalidateNetwork()
    {
        _presentationRevision++;
        _presentations?.Invalidate(network: true);
    }

    internal void InheritPresentation(GameSession previous)
    {
        if (previous.RuntimeIdentity != RuntimeIdentity || previous._presentations == null) return;
        _presentations = previous._presentations.Fork(this);
        if (previous._presentationRevision != _presentationRevision)
            _presentations.Invalidate(network: true);
    }
    private PresentationIndex Presentations
    {
        get
        {
            var index = _presentations ??= new PresentationIndex(this);
            index.Refresh();
            return index;
        }
    }

    /// <summary>Resolve a visible room. Repeated reads in the same frame share an immutable view.</summary>
    public RoomPresentation PresentationFor(long roomId) => Presentations.Resolve(roomId);

    public RoomPresentation? RoomForPerson(long personId) => Presentations.ForPerson(personId);

    /// <summary>Materialize the full catalogue of built rooms only for a caller needing the entire tower.</summary>
    public IReadOnlyDictionary<long, RoomPresentation> RoomPresentations => Presentations.All;

    /// <summary>One read-only snapshot per publication, also available to detached report readers.</summary>
    public IReadOnlyDictionary<long, RoomActivityView> RoomActivity() =>
        (_presentations ??= new PresentationIndex(this)).Activity();

    // On the simulation thread. No processing nodes, callbacks, RNG draws, or writes to saved state.
    // Structure and access survive ordinary ticks. A publication indexes people and agreements once.
    // Visible rooms, inspection and reporting then read the same arrival and queue facts.
    private sealed class PresentationIndex(GameSession game)
    {
        // These maps are only written while indexing a new topology. A fork can
        // read the last complete maps without tracing every route on the next draw.
        private Dictionary<long, RoomInstance> _rooms = [];
        private Dictionary<(int Floor, int Bay), long> _walkable = [];
        private HashSet<long> _connected = [], _powered = [];
        private Dictionary<long, int> _blockedOfficeFloors = [];
        private int _plantSlots;
        private (int Structure, int Network) _topology = (-1, -1);
        private long _tick = -1;

        private readonly Dictionary<long, TenantContract> _leases = [];
        private readonly Dictionary<long, CondoOwnership> _owners = [];
        private readonly Dictionary<long, HotelBooking> _bookings = [];
        private readonly Dictionary<long, ServiceTask> _jobs = [];
        private readonly HashSet<long> _guests = [];
        private readonly Dictionary<long, int> _dispatched = [], _parked = [];
        private readonly Dictionary<long, long> _atRoom = [];
        private readonly Dictionary<long, (int Visitors, int Staff)> _passing = [];
        private readonly Dictionary<long, List<PersonState>> _inside = [], _waiting = [];
        private readonly Dictionary<long, RoomPresentation> _resolved = [];
        private Dictionary<long, (long Tick, long Assignment)> _busy = [];
        private ReadOnlyDictionary<long, RoomPresentation>? _all;
        private ReadOnlyDictionary<long, RoomActivityView>? _activity;
        private long _activityTick = -1;

        public PresentationIndex Fork(GameSession owner) => new(owner)
        {
            _rooms = _rooms, _walkable = _walkable, _connected = _connected, _powered = _powered,
            _blockedOfficeFloors = _blockedOfficeFloors, _plantSlots = _plantSlots,
            _topology = _topology, _busy = new(_busy),
            _activity = _activity, _activityTick = _activityTick
        };

        public RoomPresentation? ForPerson(long id) => _atRoom.TryGetValue(id, out long room) ? Resolve(room) : null;
        public IReadOnlyDictionary<long, RoomPresentation> All =>
            _all ??= new(_rooms.Keys.ToDictionary(id => id, Resolve));

        public IReadOnlyDictionary<long, RoomActivityView> Activity()
        {
            if (_activity != null && _activityTick == game.Tick &&
                _topology == (game.World.TopologyVersion, game.Transport.TopologyVersion)) return _activity;
            Refresh();
            _activityTick = game.Tick;
            return _activity = new(_rooms.Keys.ToDictionary(id => id, id => Resolve(id).LiveActivity));
        }

        public void Invalidate(bool network = false)
        {
            _tick = -1;
            _activity = null;
            if (network) _topology = (-1, -1);
        }

        public void OperationChanged(long id, bool availabilityChanged)
        {
            if (availabilityChanged) _busy.Remove(id);
            Invalidate();
        }

        public void Refresh()
        {
            var topology = (game.World.TopologyVersion, game.Transport.TopologyVersion);
            if (_tick == game.Tick && topology == _topology) return;
            if (topology != _topology)
            {
                _activity = null;
                IndexStructure();
                _topology = topology;
            }
            _tick = game.Tick;
            _all = null;
            _resolved.Clear();
            _leases.Clear();
            _owners.Clear();
            _bookings.Clear();
            _jobs.Clear();
            foreach (var lease in game._tenants.Values)
                if (lease.Status != TenancyStatus.Ended) _leases[lease.RoomId] = lease;
            foreach (var owner in game._ownerships.Values)
                if (owner.Status is CondoOwnershipStatus.Owned or CondoOwnershipStatus.Evacuating or CondoOwnershipStatus.PendingSale
                    || owner.Status == CondoOwnershipStatus.Cancelled && owner.ResidentIds.Any(game._people.ContainsKey))
                    _owners[owner.RoomId] = owner;
            foreach (var stay in game._hotelBookings.Values)
                if (stay.Status is HotelBookingStatus.CheckedIn or HotelBookingStatus.Reserved) _bookings[stay.RoomId] = stay;
            foreach (var task in game._serviceTasks.Values)
                if (!ServiceTaskIsTerminal(task) && IsUpkeep(task.Kind)) _jobs[task.RoomId] = task;
            IndexPeople();
        }

        private void IndexStructure()
        {
            _rooms = [];
            _walkable = [];
            _connected = [];
            _blockedOfficeFloors = [];
            _powered = [];
            _inside.Clear();
            _waiting.Clear();
            var entrance = game.Entrance;
            _plantSlots = 0;
            foreach (var room in game.World.Rooms)
            {
                _rooms.Add(room.Id, room);
                // A gallery/atrium void does not create another entrance or a walkable surface.
                if (RoomVisualProfile.For(room.DefinitionId).Activity == RoomActivityPolicy.Circulation)
                    for (int bay = room.X; bay < room.X + game.World.RoomWidth(room); bay++)
                        _walkable.Add((room.Floor, bay), room.Id);
                if (OfficeCatalog.Find(room.DefinitionId) is { } office)
                {
                    if (game.BlockedOfficeFloor(entrance, room.X, room.Floor, office.Height) is int blocked)
                        _blockedOfficeFloors[room.Id] = blocked;
                    else _connected.Add(room.Id);
                    continue;
                }
                if (HotelCatalog.Find(room.DefinitionId)?.StepFree == true && !game.HotelPath(room,true)) continue;
                if (entrance == null || !game.Transport.CanAccessAny(entrance.Floor, entrance.X,
                    room.X, [room.Floor], TransportActivity.Public)
                    || game.World.Catalog.Get(room.DefinitionId).RequiresReturnRoute(room)
                    && !game.Transport.CanReach(room.Floor, room.X, entrance.Floor, entrance.X)) continue;
                _connected.Add(room.Id);
                if (room.DefinitionId == "utility-room" && game.OperationFor(room.Id) is { Open: true, Staff: > 0 })
                    _plantSlots += game.Rules.For(room.DefinitionId)!.Capacity;
            }
            // Same increasing-ID supply allocation as HasUtilities. Plants contribute to a common pool.
            _powered.UnionWith(game.Metered ? _rooms.Keys.Where(game.HasUtilities) : _rooms.Keys.Order().Take(MunicipalUtilityCapacity + _plantSlots));
            foreach (var id in _busy.Keys.Where(id => !_rooms.ContainsKey(id)).ToArray()) _busy.Remove(id);
        }

        private void IndexPeople()
        {
            _atRoom.Clear();
            _passing.Clear();
            _guests.Clear();
            _dispatched.Clear();
            _parked.Clear();
            foreach (var list in _inside.Values) list.Clear();
            foreach (var list in _waiting.Values) list.Clear();
            foreach (var p in game._people.Values)
            {
                if (p.Role == "Guest" && p.Activity != PersonActivity.Leaving) _guests.Add(p.RoomId);
                if (p.Role == "Staff" && !p.IsDisplaced)
                    _dispatched[p.RoomId] = _dispatched.GetValueOrDefault(p.RoomId) + 1;
                // A shopping driver can be at the counter while their car stays in the garage.
                if (p.Role == "Driver" && (p.Activity == PersonActivity.Visiting || game._outings.ContainsKey(p.Id)))
                {
                    long garage = game.AssignmentRoom(p);
                    _parked[garage] = _parked.GetValueOrDefault(garage) + 1;
                }
                bool outside = p.Activity == PersonActivity.WaitingForService
                    && game.DiningOrderFor(p.Id) is not { AtTable: true };
                long id = p.RoomId;
                if (p.Role == "Guest" && game.BookingForPerson(p.Id) is { DeskRoomId: long desk, DeskArrivedAt: > 0 } ticketed)
                {
                    id = desk;
                    outside = ticketed.Plan!.DeskDueAt == 0;
                }
                else if (p.Activity == PersonActivity.Arriving && p.Role == "Guest" && game.HotelOrderFor(p.Id) is
                    { Status: "Waiting", Design: not "hotel-pantry" }) outside = true;
                else if (p.Activity == PersonActivity.Working && p.ServiceTargetId is long jobSite)
                    id = jobSite;
                else if (p.Activity == PersonActivity.Arriving && game._serviceVisits.TryGetValue(p.Id, out var ticket) &&
                    ticket.ArrivedAt != null && ticket.Slot == null)
                    outside = true;
                else if (p.Activity == PersonActivity.Arriving &&
                    game._visits.TryGetValue(p.Id, out var booking) && booking.ArrivedAt != null && booking.Receipt == null)
                {
                    id = booking.RoomId;
                    outside = true;
                }
                else if (p.Activity is not (PersonActivity.Visiting or PersonActivity.BeingServed or PersonActivity.WaitingForService))
                {
                    // Travellers contribute only on actual public walking surfaces. Never use a
                    // destination, a passing lift or the in-between height of a stair as presence.
                    if (!game.Transport.TryGetCorridorBay(p.Id, out var bay) || !_walkable.TryGetValue(bay, out id)) continue;
                    var passing = _passing.GetValueOrDefault(id);
                    if (p.Role == "Staff") passing.Staff++;
                    else passing.Visitors++;
                    _passing[id] = passing;
                }
                if (!_rooms.ContainsKey(id)) continue;
                // A hold only reserves a place. Pending arrivals wait on the
                // apron. Only a paid guest earns an interior marker.
                if (!outside && p.Activity != PersonActivity.Working && LeisureCatalog.IsVenue(_rooms[id].DefinitionId)
                    && !game.LeisureSlotFor(p.Id).HasValue) continue;
                _atRoom.Add(p.Id, id);
                var target = outside ? _waiting : _inside;
                if (!target.TryGetValue(id, out var people)) target[id] = people = [];
                people.Add(p);
            }
            foreach (var list in _waiting.Values)
                if (list.Count > 1) list.Sort(CompareQueue);
        }

        private int CompareQueue(PersonState first, PersonState second)
        {
            if (game._serviceVisits.TryGetValue(first.Id, out var f) && game._serviceVisits.TryGetValue(second.Id, out var s))
                return (f.ArrivedAt, f.Id).CompareTo((s.ArrivedAt, s.Id));
            var a = game.FoodForPerson(first.Id);
            var b = game.FoodForPerson(second.Id);
            return (a?.QueuedAt, a?.Id, first.Id).CompareTo((b?.QueuedAt, b?.Id, second.Id));
        }

        private static IReadOnlyList<PersonState> Freeze(List<PersonState>? people) =>
            people is { Count: > 0 } ? Array.AsReadOnly(people.ToArray()) : Array.Empty<PersonState>();

        private int Capacity(RoomActivityPolicy activity, RoomInstance room, BusinessRule rule) => activity switch
        {
            RoomActivityPolicy.Restroom => game.CurrentTuning.RestroomCapacity,
            RoomActivityPolicy.Circulation when room.DefinitionId == "subway" => rule.Capacity,
            RoomActivityPolicy.Circulation or RoomActivityPolicy.Plant or RoomActivityPolicy.Dispatch
                or RoomActivityPolicy.ServiceOnly => 0,
            _ => rule.Capacity
        };

        // Read the same admission and queue index as the inspector, without materializing a
        // RoomPresentation, occupant array and visual state for every off-screen room.
        public (int X, int Present, int Capacity, int Waiting) Places(long id)
        {
            var room = _rooms[id];
            var activity = RoomVisualProfile.For(room.DefinitionId).Activity;
            int capacity = activity == RoomActivityPolicy.Parking ? 0 :
                Capacity(activity, room, game.Rules.For(room.DefinitionId)!);
            int waiting = _waiting.GetValueOrDefault(id)?.Count ?? 0;
            int present = 0;
            if (capacity > 0 && _inside.TryGetValue(id, out var occupants))
                foreach (var person in occupants)
                    if (person.Role != "Staff") present++;
            // These stores include customers in line in their "At store" count.
            if (room.DefinitionId is "shop" or "electronics" or "video-games" or "sporting-goods" or "computer-store"
                || ConstructionWorld.IsExpandedFashionStore(room.DefinitionId)) present += waiting;
            return (room.X, present, capacity, waiting);
        }

        public RoomPresentation Resolve(long id)
        {
            if (_resolved.TryGetValue(id, out var result)) return result;
            var room = _rooms[id];
            var profile = RoomVisualProfile.For(room.DefinitionId);
            var rule = game.Rules.For(room.DefinitionId)!;
            var op = game.OperationFor(id);
            var task = _jobs.GetValueOrDefault(id);
            bool powered = _powered.Contains(id);
            bool connected = _connected.Contains(id);
            // Hotel hours constrain new bookings. A checked-in guest still has a room overnight.
            string reason = op == null ? "Not commissioned" : !op.Open ? "Closed by manager" :
                _blockedOfficeFloors.TryGetValue(id, out int blocked) ? OfficeAccessWarning(blocked, room.X) :
                !connected && HotelCatalog.Find(room.DefinitionId)?.StepFree == true ? "No step-free route" :
                !connected ? LeisureCatalog.IsVenue(room.DefinitionId) || DecorCatalog.IsSmallRoom(room.DefinitionId) ||
                    room is { DefinitionId: "subway", LegacySubway: false }
                    ? "No round trip to a ground lobby" : "No route from a ground lobby" :
                game.OperationIssue(op, rule, powered, checkHours: profile.Activity != RoomActivityPolicy.Hotel) ?? "";

            var occupants = Freeze(_inside.GetValueOrDefault(id));
            var waiting = Freeze(_waiting.GetValueOrDefault(id));
            int staff = 0, serving = 0;
            foreach (var person in occupants)
            {
                if (person.Role == "Staff") staff++;
                if (person.Activity == PersonActivity.BeingServed && game.FoodForPerson(person.Id)?.Status == FoodOrderStatus.Serving)
                    serving++;
            }
            int capacity = Capacity(profile.Activity, room, rule);
            (int work, int limit) = profile.Activity switch
            {
                RoomActivityPolicy.Parking => (_parked.GetValueOrDefault(id), capacity),
                RoomActivityPolicy.Counter => (serving, op?.Staff ?? 0),
                RoomActivityPolicy.Dispatch => (_dispatched.GetValueOrDefault(id), ServiceCapacity(ServiceCatalog.Find(room.DefinitionId)!, op?.Staff ?? 0)),
                RoomActivityPolicy.Plant when connected && op is { Open: true, Staff: > 0 } =>
                    (Math.Max(0, _powered.Count - MunicipalUtilityCapacity), _plantSlots),
                _ => (0, 0)
            };

            string assignment = "";
            long agreement = 0;
            RoomVisualState? primary = null;
            if (game.FittingDecor(id))
            {
                assignment = "Under construction";
                primary = RoomVisualState.Construction;
            }
            HotelReadiness? hotel = null;
            switch (profile.Vacancy)
            {
                case RoomVacancyPolicy.Lease:
                    var lease = _leases.GetValueOrDefault(id);
                    agreement = lease?.Id ?? 0;
                    assignment = lease?.Status switch
                    {
                        null => "Unassigned",
                        TenancyStatus.Departing => "Moving out",
                        TenancyStatus.Notice => "Lease on notice",
                        _ => lease.Kind == "Home" ? "Household assigned" : "Leased"
                    };
                    if (game.OfficeFitting(id))
                    {
                        assignment = "Under construction";
                        primary = RoomVisualState.Construction;
                    }
                    else if (lease == null && op != null && (profile.Activity != RoomActivityPolicy.Household || reason.Length == 0))
                        primary = RoomVisualState.Vacant;
                    break;
                case RoomVacancyPolicy.Ownership:
                    var owner = _owners.GetValueOrDefault(id);
                    agreement = owner?.Id ?? 0;
                    assignment = owner?.Status switch
                    {
                        CondoOwnershipStatus.PendingSale => "Pending sale",
                        CondoOwnershipStatus.Owned => "Owned",
                        null => "Unsold",
                        _ => "Moving out"
                    };
                    if (owner == null && reason.Length == 0) primary = RoomVisualState.Vacant;
                    break;
                case RoomVacancyPolicy.HotelInventory:
                    var booking = _bookings.GetValueOrDefault(id);
                    agreement = booking?.Id ?? 0;
                    hotel = op is not { Open: true, Condition: >= 30 } || !connected || !powered
                        ? HotelReadiness.Unavailable : game.HotelReadinessFor(op, booking, _guests.Contains(id),
                            task != null && ServiceTaskIsClaimed(task) ? task : null);
                    assignment = booking?.Status switch
                    {
                        HotelBookingStatus.CheckedIn => "Checked in",
                        HotelBookingStatus.Reserved => "Reserved",
                        _ when hotel == HotelReadiness.Available => "Ready",
                        _ => ""
                    };
                    primary = hotel switch
                    {
                        HotelReadiness.Reserved => RoomVisualState.Reserved,
                        HotelReadiness.Dirty => RoomVisualState.Dirty,
                        HotelReadiness.Cleaning => RoomVisualState.Cleaning,
                        HotelReadiness.Maintenance => RoomVisualState.Maintenance,
                        HotelReadiness.Available => RoomVisualState.Vacant,
                        _ => null
                    };
                    break;
            }

            // Short visual hold near a boundary, never override assignment or a hard state.
            // A cold read (including a load or returning after an absence) uses the entry threshold.
            RoomVisualState Activity(bool retain) =>
                OfficeCatalog.IsRoom(room.DefinitionId)
                    ? profile.ResolveActivity(occupants.Count(p => p.Role == "Worker"), 0, capacity, 0, 0, 0, retain)
                    : profile.ResolveActivity(room.DefinitionId == "daycare" ? game.DaycareSlots(id).Length : occupants.Count - staff,
                        staff, capacity, waiting.Count, work, limit, retain);
            var state = primary ?? (reason.Length > 0 ? RoomVisualState.Closed : Activity(false));
            if (UtilityCatalog.IsRoom(room.DefinitionId) && game.UtilityInfo(id) is {} plant)
            {
                reason=plant.Status;
                state=game.FittingUtility(id) ? RoomVisualState.Construction :
                    plant.State is "Offline" or "Disconnected" ? RoomVisualState.Closed :
                    plant.Utilization >= .8 ? RoomVisualState.Busy :
                    plant.Utilization >= .1 || task?.Status==ServiceTaskStatus.InProgress ? RoomVisualState.SomePeople : RoomVisualState.Quiet;
                powered=game.HasUtilities(id);
                work=(int)(plant.Utilization*100);
                limit=100;
            }
            if (state == RoomVisualState.Busy) _busy[id] = (game.Tick, agreement);
            else if (primary == null && reason.Length == 0 && _busy.TryGetValue(id, out var prior)
                && prior.Assignment == agreement && game.Tick - prior.Tick <= 30 && Activity(true) == RoomVisualState.Busy)
                state = RoomVisualState.Busy;
            else _busy.Remove(id);
            var passing = _passing.GetValueOrDefault(id);
            return _resolved[id] = new RoomPresentation(room, profile, state, assignment, reason, powered,
                capacity, staff, occupants, waiting, work, limit, task, hotel)
            {
                PassingVisitors = passing.Visitors, PassingStaff = passing.Staff,
                Fitting = game.FittingService(id) || game.FittingVenue(id),
                Unassigned = profile.Vacancy switch
                {
                    RoomVacancyPolicy.Lease when profile.Activity == RoomActivityPolicy.Household => !_leases.ContainsKey(id),
                    RoomVacancyPolicy.Ownership => !_owners.ContainsKey(id),
                    _ => false
                }
            };
        }
    }
}
