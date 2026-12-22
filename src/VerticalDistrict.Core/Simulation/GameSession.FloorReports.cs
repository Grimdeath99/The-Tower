using System.Collections.Immutable;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    /// <summary>Called by the world owner alongside ReadAnalytics, before another tick or command.</summary>
    public ImmutableArray<FloorSample> CaptureFloorSamples(TowerReport report)
    {
        if (Tick != report.Tick) throw new InvalidOperationException("The analytics snapshot has expired.");

        // Use the existing settlement boundaries and classification, even at midnight.
        // Entries for former rooms still count towards gross revenue on their original floor.
        var revenue = new Dictionary<long, long>();
        var removed = new Dictionary<int, long>();
        foreach (var row in report.Finance.Transactions)
        {
            if (FinanceClassification.Classify(row.Entry.Category, row.Entry.AmountMinor) != FinancialFlowKind.OperatingRevenue)
                continue;
            if (row.CanLocate && row.RoomId is long id)
                revenue[id] = checked(revenue.GetValueOrDefault(id) + row.Entry.AmountMinor);
            else if (row.Floor is int level)
                removed[level] = checked(removed.GetValueOrDefault(level) + row.Entry.AmountMinor);
        }

        // FloorPerformance already combines wings and uses only the designated floor of a tall room.
        var samples = ImmutableArray.CreateBuilder<FloorSample>();
        var grid = ReadGrid();
        var index = Presentations;
        foreach (var floor in report.Floors)
        {
            bool hasRemoved = removed.Remove(floor.Floor, out long former);
            var rooms = ImmutableArray.CreateBuilder<RoomCounters>(floor.Rooms.Length + (hasRemoved ? 1 : 0));
            foreach (var room in floor.Rooms)
            {
                var (x, present, capacity, waiting) = index.Places(room.RoomId);
                int zone = grid.Branches.At(floor.Floor, x);
                var output = grid.Output[zone];
                double kw = output.Consumers.TryGetValue(room.RoomId, out var consumer)
                    ? consumer.Power.Demand : output.Devices.GetValueOrDefault(room.RoomId)?.Draw ?? 0;
                rooms.Add(new(present, capacity, waiting, checked((long)Math.Round(kw * 1000)),
                    room.Satisfaction, 1, revenue.GetValueOrDefault(room.RoomId)));
            }
            if (hasRemoved) rooms.Add(default(RoomCounters) with { RevenueCents = former });
            samples.Add(new(floor.Floor, rooms.MoveToImmutable()));
        }
        foreach (var (level, gross) in removed)
            samples.Add(new(level, [default(RoomCounters) with { RevenueCents = gross }]));
        return samples.ToImmutable();
    }
}
