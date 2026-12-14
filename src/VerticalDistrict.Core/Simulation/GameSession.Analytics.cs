namespace VerticalDistrict.Core.Simulation;

public sealed record InventoryRatio(string Model, int Occupied, int Total, int Ready = 0)
{
    public double? Percent => Total == 0 ? null : 100d * Occupied / Total;
}

public sealed record FloorPerformance(int Floor, string? Model, InventoryRatio? Inventory, double? AverageWait,
    double? Satisfaction, int Waiting, int Severity, string Reason, ConditionRoom[] Rooms);

/// <summary>One read on the engine thread. All period values share the same boundaries and simulation tick.</summary>
public sealed record TowerReport(long Tick, AnalyticsScope Scope, FinanceReport Finance, TrafficReport Traffic,
    ConditionReport Conditions, InventoryRatio[] Inventory, FloorPerformance[] Floors, int Inside, int Registered)
{
    public static double? Load(int demand, int supply) => supply > 0 ? demand * 100d / supply : null;
    public static double? PercentagePoints(InventoryRatio current, InventoryRatio previous) =>
        current.Model == previous.Model ? current.Percent - previous.Percent : null;
    public static double? RelativeChange(long current, long previous) =>
        previous == 0 ? null : 100d * ((double)current - previous) / Math.Abs((double)previous);
}

public sealed partial class GameSession
{
    public int TodayDepartures => _todayDepartures;
    public int TodayAbandoned => _todayAbandoned;

    public TowerReport ReadAnalytics(AnalyticsScope scope, long? financeRoomId = null)
    {
        if (scope.Days is not (0 or 1 or 7 or 30)) throw new ArgumentOutOfRangeException(nameof(scope));
        var conditions = ConditionAnalytics(scope);
        var traffic = TrafficAnalytics(scope);
        var finance = FinancialAnalytics(scope, financeRoomId);
        var leased = _tenants.Values.Where(t => t.Status is TenancyStatus.Active or TenancyStatus.Notice)
            .Select(t => t.RoomId).ToHashSet();
        var roomsById = World.Rooms.ToDictionary(r => r.Id);
        var eligible = conditions.Rooms.Where(r => r.Model is "Office" or "Home").Where(r =>
        {
            var room = roomsById[r.RoomId];
            return leased.Contains(room.Id) || Ready(room, _operations[room.Id], Rules.For(room.DefinitionId)!, false);
        }).Select(r => r.RoomId).ToHashSet();
        var condos = conditions.Rooms.Where(r => r.Model == "Condo").ToDictionary(r => r.RoomId, r => CondoStateFor(r.RoomId));
        var hotel = conditions.Rooms.Where(r => r.Model == "Hotel").ToDictionary(r => r.RoomId, r => HotelStateFor(r.RoomId));

        InventoryRatio? Ratio(string? model, IEnumerable<ConditionRoom> rooms)
        {
            if (model is not ("Home" or "Office" or "Hotel" or "Condo")) return null;
            var ids = rooms.Where(r => r.Model == model).Select(r => r.RoomId).ToArray();
            if (model == "Hotel")
            {
                var states = ids.Select(id => hotel[id]).ToArray();
                return new(model, states.Count(s => s == HotelReadiness.Occupied),
                    states.Count(s => s is HotelReadiness.Available or HotelReadiness.Reserved or HotelReadiness.Occupied),
                    states.Count(s => s == HotelReadiness.Available));
            }
            if (model == "Condo")
                return new(model, ids.Count(id => condos[id] == CondoAvailability.Owned),
                    ids.Count(id => condos[id] is CondoAvailability.Available or CondoAvailability.PendingSale or CondoAvailability.Owned));
            return new(model, ids.Count(leased.Contains), ids.Count(eligible.Contains));
        }

        var ratios = new[] { "Office", "Home", "Hotel", "Condo" }
            .Where(m => scope.Model == null || scope.Model == m).Select(m => Ratio(m, conditions.Rooms)!).ToArray();
        var byFloor = conditions.Rooms.ToLookup(r => r.Floor);
        var byStop = traffic.Floors.ToDictionary(r => r.Floor);
        var alerts = conditions.Alerts.ToLookup(a => a.Floor);
        var floors = new List<FloorPerformance>();
        foreach (var floor in World.Floors.OrderDescending())
        {
            if (scope.Floor != null && floor != scope.Floor) continue;
            var rooms = byFloor[floor].ToArray();
            if (scope.Model != null && rooms.Length == 0) continue;
            var models = rooms.Select(r => r.Model).Distinct().Take(2).ToArray();
            string? use = models.Length switch { 0 => null, 1 => models[0], _ => "Mixed" };
            var warning = alerts[floor].OrderByDescending(a => a.Severity == "Critical").ThenBy(a => a.Id, StringComparer.Ordinal).FirstOrDefault();
            var rides = byStop.GetValueOrDefault(floor);
            floors.Add(new(floor, use, Ratio(use, rooms), rides?.AverageWait,
                rooms.Length > 0 ? rooms.Average(r => r.Satisfaction) : null, rides?.Waiting ?? 0,
                warning == null ? 0 : warning.Severity == "Critical" ? 2 : 1,
                warning?.Condition ?? "No active issues", rooms));
        }
        return new(Tick, scope, finance, traffic, conditions, ratios, floors.ToArray(), PhysicalPopulation, RegisteredPopulation);
    }
}
