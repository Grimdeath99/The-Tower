using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Category and status use the names returned by ManagementDirectory. Blank or All clears a facet.</summary>
public sealed record DirectoryQuery(string Mode = "Rooms", string Search = "", string Category = "",
    string Status = "", string Sort = "Room", int? Floor = null);

public sealed record DirectoryRow(string Key, long RoomId, long? TenantId, int Floor, string Address,
    string Name, string Facility, string Model, string Category, string State, bool Open, int Condition,
    int Cleanliness, int Satisfaction, int Severity, string Issue, ServiceTask? Task);

/// <summary>AllCount and the exclusive category counts share the same search, status and floor filters.</summary>
public sealed record DirectoryReport(DirectoryRow[] Rows, int AllCount,
    IReadOnlyDictionary<string, int> Categories, string[] Statuses);

public sealed partial class GameSession
{
    /// <summary>A selection remains addressable by ID when a filter hides it. Never reuse its list index.</summary>
    public DirectoryRow? ManagedRoom(long roomId, Func<TenantContract,string>? tenantName = null)
        => ManagementDirectory(new(Search: $"#{roomId}"), tenantName).Rows.FirstOrDefault();

    public DirectoryReport ManagementDirectory(DirectoryQuery query, Func<TenantContract,string>? tenantName = null)
    {
        if (query.Mode is not ("Rooms" or "Tenants" or "Operations" or "Health" or "Tasks" or "Staff"))
            throw new ArgumentOutOfRangeException(nameof(query), query.Mode, "Unknown directory mode.");

        // Index once per read. Jobs can share a target even though contracts and ownership are exclusive.
        var tenants = _tenants.Values.Where(t => t.Status != TenancyStatus.Ended).ToDictionary(t => t.RoomId);
        var owners = _ownerships.Values.Where(o => o.Status is CondoOwnershipStatus.PendingSale
            or CondoOwnershipStatus.Owned or CondoOwnershipStatus.Evacuating).ToDictionary(o => o.RoomId);
        var departingBuyers = _ownerships.Values.Where(o => o.Status == CondoOwnershipStatus.Cancelled &&
            o.ResidentIds.Any(_people.ContainsKey)).Select(o => o.RoomId).ToHashSet();
        var jobs = _serviceTasks.Values.Where(t => !ServiceTaskIsTerminal(t)).ToLookup(t => t.RoomId);
        var bookings = _hotelBookings.Values.Where(b => b.Status is HotelBookingStatus.Reserved or HotelBookingStatus.CheckedIn)
            .ToDictionary(b => b.RoomId);
        var guests = _people.Values.Where(p => p.Role == "Guest" && p.Activity != PersonActivity.Leaving)
            .Select(p => p.RoomId).ToHashSet();
        var problems = ConditionIssues(new());
        var alerts = problems.Alerts.Where(a => a.RoomId.HasValue).ToLookup(a => a.RoomId!.Value);
        var complaints = problems.Complaints.ToLookup(c => c.RoomId);
        var entrance = Entrance;
        var supplied = Metered ? World.Rooms.Where(r=>HasUtilities(r.Id)).Select(r=>r.Id).ToHashSet() : World.Rooms.OrderBy(r => r.Id).Take(UtilityCapacity).Select(r => r.Id).ToHashSet();
        var search = query.Search.Trim();
        if (search.StartsWith("Room #",StringComparison.OrdinalIgnoreCase)) search = search[5..];
        int dash = search.LastIndexOf('-');
        bool exactAddress = dash > 0 && int.TryParse(search.AsSpan(dash + 1), out _) &&
            TryDirectoryFloor(search[..dash],out _);
        int? floorSearch = TryDirectoryFloor(search, out int requestedFloor) ? requestedFloor : null;
        long? exact = search.StartsWith('#') && long.TryParse(search.AsSpan(1), out var requestedId)
            ? requestedId : null;
        var rows = new List<DirectoryRow>();
        var statusOptions = new HashSet<string>(StringComparer.Ordinal);
        var categories = new SortedDictionary<string,int>(StringComparer.Ordinal);
        foreach (var floor in World.Rooms.GroupBy(r => r.Floor))
        {
            string label = floor.Key switch { 0 => "G", < 0 => $"B{-floor.Key}", _ => $"{floor.Key}F" };
            foreach (var (room, index, task) in FloorRows(floor))
            {
                long id = room.Id;
                if ((exact.HasValue && id != exact) || !_operations.TryGetValue(id, out var op)) continue;
                var rule = Rules.For(room.DefinitionId)!;
                var tenant = tenants.GetValueOrDefault(id);
                var definition = World.Catalog.Get(room.DefinitionId);
                if (query.Mode == "Tenants" && tenant == null && definition.Office == null) continue;
                // Keep one address, one row and one lease when filtering from an upper floor.
                bool Covers(int? level) => !level.HasValue || level >= room.Floor
                    && level < room.Floor + (definition.Office?.Height ?? 1);
                if (!Covers(query.Floor) || !Covers(floorSearch)) continue;
                if (query.Mode == "Staff" && op.Staff == 0 && rule.Staff == 0 && rule.Model != "Service") continue;
                if (query.Mode is ("Operations" or "Staff") && rule.Model is ("Office" or "Home" or "Condo")) continue;

                var category = DirectoryCategory(definition.Category);
                var facility = room.LobbyHeight is int height ? World.Catalog.GetLobby(height).Name : definition.Service?.Name ?? definition.Name;
                var owner = owners.GetValueOrDefault(id);
                var address = $"{label}-{index}";
                if (exactAddress && !search.Equals(address,StringComparison.OrdinalIgnoreCase)) continue;
                string name = tenant != null ? tenantName?.Invoke(CloneTenant(tenant)) ??
                    (OfficeCompany(id) is { Length: > 0 } employer ? employer
                        : tenant.Kind == "Office" ? $"Office tenant {tenant.Id}" : $"Household {tenant.Id}")
                    : owner != null ? owner.Status switch
                    {
                        CondoOwnershipStatus.PendingSale => $"Buyer #{owner.OwnerId}",
                        CondoOwnershipStatus.Owned => $"Owner #{owner.OwnerId}",
                        _ => $"Former owner #{owner.OwnerId}"
                    } : facility;
                if (query.Mode == "Tasks") name = $"{DirectoryWork(task!.Kind)} #{task.Id}";

                // Same public route graph as IsAccessible, explored once for all destinations.
                int? blockedLevel = definition.Office == null ? null
                    : BlockedOfficeFloor(entrance, room.X, room.Floor, definition.Height);
                bool access = definition.Office != null ? blockedLevel == null : entrance != null &&
                    Transport.CanAccessAny(entrance.Floor, entrance.X, room.X, [room.Floor], TransportActivity.Public)
                    && (!definition.RequiresReturnRoute(room)
                        || Transport.CanReach(room.Floor, room.X, entrance.Floor, entrance.X));
                bool utilities = supplied.Contains(id);
                var (severity, issue) = DirectoryIssue(op, rule, access, utilities, task,
                    alerts[id].FirstOrDefault(), complaints[id].FirstOrDefault());
                if (blockedLevel.HasValue) (severity, issue) = (2, OfficeAccessWarning(blockedLevel.Value, room.X));
                bool noStaff = definition.Service is { } service ? ServiceCapacity(service, op.Staff) == 0 : op.Staff < rule.Staff;
                bool blocked = !access || !utilities || noStaff ||
                    op.Condition < 30 || op.Cleanliness < 35 || op.Dirty;
                // Use the room's edited shift. Opening on a partial team still offers
                // the places the staff can cover. A paused queue can finish old work.
                var shift = _facilities.GetValueOrDefault(id);
                bool offHours = shift == null ? !DuringHours(op, rule)
                    || definition.Office?.WorksOn(Day) == false : !OnShift(shift);
                string operating = OfficeFitting(id) || FittingDecor(id) ? "Construction" : !op.Open ? "Closed" : shift != null && Tick < shift.ReadyAt ? "Fitting out" :
                    blocked ? "Blocked" : offHours ? "Off hours" : shift?.Paused == true ? "Intake paused" : "Open";
                string state = query.Mode switch
                {
                    "Tasks" => DirectoryTaskState(task!.Status),
                    "Staff" => op.Staff < rule.Staff ? "Understaffed" : $"{op.Staff} staff",
                    "Operations" => operating,
                    "Health" => task != null ? DirectoryTaskState(task.Status) :
                        !utilities ? "No utilities" : !access ? "No access" :
                        NeedsCleaning(op) ? "Cleaning" : NeedsMaintenance(op) ? "Repair" :
                        severity > 0 ? "Attention" : "Clear",
                    _ => rule.Model switch
                    {
                        "Office" when OfficeFitting(id) => "Construction",
                        "Office" or "Home" => tenant?.Status switch
                        {
                            TenancyStatus.Notice => "Notice",
                            TenancyStatus.Departing => "Leaving",
                            TenancyStatus.Active => "Leased",
                            _ when rule.Model == "Home" && (!op.Open || blocked) => "Unavailable",
                            _ => "Vacant"
                        },
                        "Condo" => owner?.Status switch
                        {
                            CondoOwnershipStatus.Owned => "Owner occupied",
                            CondoOwnershipStatus.PendingSale => "Pending sale",
                            CondoOwnershipStatus.Evacuating => "Leaving",
                            _ when departingBuyers.Contains(id) => "Leaving",
                            _ when !op.Open || blocked => "Unavailable",
                            _ => "Vacant"
                        },
                        // Report the booking separately from current operating readiness.
                        "Hotel" => bookings.GetValueOrDefault(id)?.Status switch
                        {
                            HotelBookingStatus.Reserved => "Reserved",
                            HotelBookingStatus.CheckedIn => "Occupied",
                            _ when guests.Contains(id) => "Occupied",
                            _ when !op.Open || !access || !utilities || op.Condition < 30 => "Unavailable",
                            _ when task != null && IsUpkeep(task.Kind) && ServiceTaskIsClaimed(task) =>
                                task.Kind == ServiceTaskKind.Maintenance ? "Maintenance" : "Cleaning",
                            _ when op.Dirty || op.Cleanliness < 35 || StockFor(id)?.DirtyLinen > 0 => "Dirty",
                            _ => "Vacant"
                        },
                        _ => operating
                    }
                };
                if (search.Length > 0 && !exact.HasValue && !exactAddress && !floorSearch.HasValue)
                {
                    var fields = $"{id} {name} {address} {facility} {definition.Category} {category} {room.DefinitionId} {rule.Model} Floor {label} Floor {floor.Key} {state} {issue}";
                    if (room.DefinitionId == "studio") fields += " Studio Apartment";
                    if (definition.Local is { } local) fields += $" {local.Origin} {local.Country} {local.Role}";
                    if (room.DefinitionId == "shop") fields += " Corner Shop Corner Store";
                    if (definition.Office is { } office) fields += $" {office.Group} {office.PackId}";
                    if (definition.Service is { } profile)
                        fields += $" {definition.Name} {profile.Group} {profile.PackId} {profile.PackId.Replace('_', '-')}";
                    if (tenant != null) fields += $" Lease #{tenant.Id}";
                    if (tenant?.CompanyId > 0) fields += $" {CompanyName(tenant.CompanyId)} Company #{tenant.CompanyId}";
                    if (task != null) fields += $" Job #{task.Id} Worker #{task.WorkerPersonId}";
                    if (!fields.Contains(search,StringComparison.OrdinalIgnoreCase) && !(tenant?.CompanyId > 0 &&
                        CompanyNames.Key(search) is { Length: > 0 } companyKey && CompanyNames.Key(CompanyName(tenant.CompanyId)).Contains(companyKey, StringComparison.Ordinal))) continue;
                }

                bool matches = NoDirectoryFilter(query.Status);
                void Facet(string status)
                {
                    statusOptions.Add(status);
                    if (string.Equals(query.Status, status, StringComparison.OrdinalIgnoreCase)) matches = true;
                }
                if (query.Mode != "Staff") Facet(state);
                else Facet(op.Staff < rule.Staff ? "Understaffed" : "Staffed");
                if (query.Mode is "Rooms" or "Staff" or "Operations") Facet(operating);
                if (severity > 0) Facet("Needs attention");
                if (task != null && IsUpkeep(task.Kind) && query.Mode != "Tasks") Facet("Under maintenance");
                if (query.Mode is "Tasks" or "Health")
                {
                    if (NeedsCleaning(op)) Facet("Cleaning");
                    if (NeedsMaintenance(op)) Facet("Repair");
                }
                if (!matches) continue;
                categories[category] = categories.GetValueOrDefault(category) + 1;
                if (!NoDirectoryFilter(query.Category) &&
                    !string.Equals(query.Category,category,StringComparison.OrdinalIgnoreCase)) continue;
                var key = query.Mode switch { "Tasks" => $"task:{task!.Id}", "Tenants" when tenant != null => $"tenant:{tenant.Id}", _ => $"room:{id}" };
                rows.Add(new(key, id, tenant?.Id, floor.Key, address, name, facility, rule.Model, category, state,
                    op.Open, op.Condition, op.Cleanliness, _experiences[id].Satisfaction, severity, issue, task));
            }
        }

        // Retain a selected facet even after it empties, so the control never implies an unfiltered list.
        if (!NoDirectoryFilter(query.Status)) statusOptions.Add(query.Status);
        if (!NoDirectoryFilter(query.Category)) categories.TryAdd(query.Category, 0);
        bool descending = query.Sort.StartsWith('-');
        var sorted = query.Sort.TrimStart('-') switch
        {
            "Floor" => descending ? rows.OrderBy(r => r.Floor) : rows.OrderByDescending(r => r.Floor),
            "Issues" => descending ? rows.OrderBy(r => r.Severity) : rows.OrderByDescending(r => r.Severity),
            "Category" => Order(r => r.Category, StringComparer.Ordinal),
            "Status" => Order(r => r.State, StringComparer.Ordinal),
            "Name" => Order(r => r.Name, StringComparer.OrdinalIgnoreCase),
            "Condition" => Order(r => r.Condition),
            "Cleanliness" => Order(r => r.Cleanliness),
            "Satisfaction" => Order(r => r.Satisfaction),
            _ => Order(r => r.RoomId)
        };
        // Input order is the physical left-to-right order within a floor.
        return new(sorted.ThenByDescending(r => r.Floor).ToArray(), categories.Values.Sum(), categories,
            statusOptions.Order(StringComparer.Ordinal).ToArray());

        // Keep a single physical address even when multiple jobs appear in the task list.
        IEnumerable<(RoomInstance Room, int Index, ServiceTask? Job)> FloorRows(IEnumerable<RoomInstance> rooms)
        {
            int index = 0;
            foreach (var room in rooms.OrderBy(r => r.X).ThenBy(r => r.Id))
            {
                index++;
                var active = jobs[room.Id];
                if (query.Mode == "Tasks")
                {
                    foreach (var job in active) yield return (room, index, job);
                }
                else yield return (room, index, active.FirstOrDefault(t => IsUpkeep(t.Kind)) ?? active.FirstOrDefault());
            }
        }

        IOrderedEnumerable<DirectoryRow> Order<T>(Func<DirectoryRow,T> get, IComparer<T>? comparer = null)
            => descending ? rows.OrderByDescending(get, comparer) : rows.OrderBy(get, comparer);
    }

    // Full address tokens must match exactly. In particular 1F-1 cannot select 11F-1 or 1F-10.
    private static bool TryDirectoryFloor(string token, out int floor)
    {
        floor = 0;
        bool explicitFloor = token.StartsWith("Floor ",StringComparison.OrdinalIgnoreCase);
        if (explicitFloor) token = token[6..].Trim();
        if (token.Equals("G",StringComparison.OrdinalIgnoreCase)) return true;
        if (token.StartsWith("B",StringComparison.OrdinalIgnoreCase) && int.TryParse(token.AsSpan(1),out int level) && level > 0)
        {
            floor = -level;
            return true;
        }
        if (token.EndsWith("F",StringComparison.OrdinalIgnoreCase))
            return int.TryParse(token.AsSpan(0, token.Length - 1),out floor);
        return explicitFloor && int.TryParse(token,out floor);
    }

    private static bool NoDirectoryFilter(string value)
        => string.IsNullOrWhiteSpace(value) || string.Equals(value,"All",StringComparison.OrdinalIgnoreCase);

    private static string DirectoryCategory(string category) => category switch
    {
        "Workplaces" => "Offices", "Homes" => "Housing", "Shopping" => "Shops",
        "Food" => "Food & Drink", "Hospitality" => "Hotels", _ => category
    };

    private static string DirectoryTaskState(ServiceTaskStatus status) =>
        status == ServiceTaskStatus.InProgress ? "In progress" : status.ToString();

    public static string DirectoryWork(ServiceTaskKind kind) => kind switch
    {
        ServiceTaskKind.Cleaning => "Cleaning",
        ServiceTaskKind.Maintenance => "Repair",
        ServiceTaskKind.CleaningAndMaintenance => "Clean + repair",
        ServiceTaskKind.Assistance => "Assistance",
        ServiceTaskKind.Linen => "Linen",
        ServiceTaskKind.Recycling => "Recycling",
        ServiceTaskKind.HotelDelivery => "Room service delivery",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private (int Severity, string Evidence) DirectoryIssue(RoomOperation op, BusinessRule rule, bool accessible,
        bool supplied, ServiceTask? task, AnalyticsAlert? alert, ComplaintState? complaint)
    {
        if (task?.Status == ServiceTaskStatus.Blocked)
            return (2, $"Job #{task.Id} blocked · {task.Reason}");
        if (!accessible) return (2, "No public route from an open ground lobby.");
        if (!supplied) return (2, Metered ? UtilityInfo(op.RoomId)?.Status ?? "Disconnected" : "No free utility slot for this room.");
        if (op.Condition < 30) return (2, $"Maintenance required · condition {op.Condition}/100.");
        if (op.Dirty || op.Cleanliness < 35) return (2, $"Cleaning required · cleanliness {op.Cleanliness}/100.");
        if (alert != null) return (alert.Severity == "Critical" ? 2 : 1, $"{alert.Condition} · {alert.Evidence}");
        if (op.Staff < rule.Staff && ServiceCatalog.Find(rule.Id) is { } service)
            return (1, $"{op.Staff} assigned · {ServiceCapacity(service, op.Staff)}/{service.Capacity} places. Assign {service.Staff} for full capacity.");
        if (op.Staff < rule.Staff) return (1, $"{op.Staff} assigned · minimum {rule.Staff} staff.");
        if (task != null) return (1, $"{DirectoryWork(task.Kind)} #{task.Id} · {DirectoryTaskState(task.Status)}");
        if (NeedsMaintenance(op)) return (1, $"Maintenance due · condition {op.Condition}/100.");
        if (NeedsCleaning(op)) return (1, $"Cleaning due · cleanliness {op.Cleanliness}/100.");
        return complaint == null ? (0, "") : (1, complaint.Message);
    }
}
