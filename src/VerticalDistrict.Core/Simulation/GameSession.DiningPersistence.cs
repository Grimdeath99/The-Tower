namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private DiningTotals[]? CaptureDining()
    {
        var today = _diningToday.Values.Where(t => t.Day == Day).ToArray();
        return today.Length == 0 ? null : today;
    }

    private void RestoreDining(DiningTotals[]? today)
    {
        foreach (var t in today ?? [])
        {
            Require(t != null && t.RoomId > 0 && t.Day == Day && t.Completed is >= 0 and <= 86400
                && t.Pickup >= 0 && t.DineIn >= 0 && (long)t.Pickup + t.DineIn <= t.Completed
                && t.Abandoned is >= 0 and <= 86400 && t.WaitSeconds is >= 0 and <= 86400L * 86400
                && _diningToday.TryAdd(t.RoomId, t), "Invalid dining report.");
        }
        foreach (var op in _operations.Values)
            if (op.KitchenNext != 0)
                Require(DiningProfileFor(op.RoomId) is { } profile && op.KitchenNext > 0
                    && op.KitchenNext <= Tick * profile.PrepPerHour + 3600, "Invalid kitchen start time.");

        var seats = new HashSet<(long, int)>();
        foreach (var o in _foodOrders.Values)
        {
            var profile = DiningProfileFor(o.RoomId);
            Require((o.Dining == null) == (profile == null), "Purchase missing its matching dining profile.");
            if (o.Dining is not { } d) continue;
            bool table = profile!.Mode == "Table";
            Require(d.AtTable == table && (d.Channel == "Pickup" && d.Seat == -1 && profile.Mode is "Mixed" or "Pickup"
                || d.Channel == "DineIn" && d.Seat >= 0 && d.Seat < profile.Seats && profile.Mode != "Pickup"),
                "Invalid dining channel or seat.");
            Require(d.PrepAt == o.ServiceStartedAt && d.ReadyAt == o.CompletesAt
                && d.ServedAt >= 0 && d.ServedAt <= Tick && d.ReleaseAt >= 0 && d.ReleaseAt <= Tick + 86400
                && d.ClearAt >= 0 && d.ClearAt <= Tick + 86400, "Invalid meal schedule.");
            Require(o.Status switch
            {
                FoodOrderStatus.Traveling => d.Stage == "Traveling",
                FoodOrderStatus.Queued => d.Stage == "Queue",
                FoodOrderStatus.Serving => d.Stage == "Preparing",
                FoodOrderStatus.Completed => d.Stage is "Ready" or "Eating" or "Clearing" or "Done",
                FoodOrderStatus.Abandoned => d.Stage is "Cancelled" or "Clearing",
                _ => false
            }, "Dining progress disagrees with purchase.");
            if (d.Stage is "Ready" or "Eating")
            {
                Require(_people.TryGetValue(o.PersonId, out var p) && p.Activity == PersonActivity.Visiting
                    && p.RoomId == o.RoomId && FoodForPerson(o.PersonId)?.Id == o.Id
                    && p.ActionAt == (d.Stage == "Ready" ? d.ReadyAt + HandoffSeconds(table) : d.ReleaseAt)
                    && p.ActionAt > Tick, "A paid meal lost its customer.");
            }
            if (d.Stage is "Clearing" or "Eating")
                Require(d.Seat >= 0 && d.ClearAt == d.ReleaseAt + ClearSeconds && d.ClearAt > Tick
                    && (d.Stage == "Eating" || d.ReleaseAt <= Tick), "Invalid table release.");
            Require(o.Status == FoodOrderStatus.Completed && d.Stage != "Ready"
                ? d.ServedAt >= o.FinishedAt && d.ServedAt > 0 : d.ServedAt == 0, "Invalid handoff.");
            if (d.Stage is "Ready" or "Eating" or "Clearing") _diningTimers.Add(o.Id);
            if (d.Seat >= 0 && d.Stage is not ("Done" or "Cancelled"))
                Require(seats.Add((o.RoomId, d.Seat)), "Two orders claim the same place.");
        }
    }
}
