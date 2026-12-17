using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private HotelServicesSnapshot? CaptureHotelServices() => _nextHotelOrder == 1 && _hotelWorkLeft.Count == 0 ? null
        : new(_nextHotelOrder, _hotelOrders.Values.ToArray(), _hotelWorkLeft.OrderBy(p => p.Key)
            .Select(p => new HotelCleaningRemainder(p.Key,p.Value)).ToArray());

    private void RestoreHotelServices(HotelServicesSnapshot? saved)
    {
        const string prefix = "Hotel tray #";
        var sales = new Dictionary<long,LedgerEntry>();
        foreach (var e in World.Ledger.Where(e => e.Category == "Sales.Food" && e.Description.StartsWith(prefix,StringComparison.Ordinal)))
        {
            int comma = e.Description.IndexOf(',');
            Require(comma > prefix.Length && long.TryParse(e.Description.AsSpan(prefix.Length,comma-prefix.Length),out long id) &&
                sales.TryAdd(id,e), "Repeated hotel tray transaction.");
        }
        foreach (var f in _facilities.Values.Where(f => f.DefinitionId == "hotel-laundry"))
            Require(f.Stock is >= 0 and <= 40, "Invalid clean linen balance.");
        var runners = _serviceTasks.Values.Where(t => t.Kind == ServiceTaskKind.HotelDelivery && !ServiceTaskIsTerminal(t))
            .ToDictionary(t => t.Id);
        if (saved == null)
        {
            Require(sales.Count == 0 && runners.Count == 0 && !_outings.Values.Any(o => o.Purpose == "HotelService" && !o.Returning),
                "Missing hotel orders.");
            return;
        }
        Require(saved.NextOrder > 0 && saved.Orders != null && saved.Interrupted != null, "Incomplete hotel services.");
        _nextHotelOrder = saved.NextOrder;
        foreach (var item in saved.Interrupted)
        {
            Require(item != null && _serviceTasks.TryGetValue(item.TaskId,out var task) && !ServiceTaskIsTerminal(task) &&
                IsUpkeep(task.Kind) && Room(task.RoomId) is { } room &&
                HotelCatalog.Find(room.DefinitionId) is { IsService: false } design &&
                item.Seconds > 0 && item.Seconds <= design.CleanMinutes * 60 && _hotelWorkLeft.TryAdd(task.Id,item.Seconds),
                "Missing or invalid interrupted hotel care.");
        }
        var redeemed = new HashSet<(long Guest, long Day, string Kind)>();
        foreach (var order in saved.Orders)
        {
            Require(order != null && order.Id > 0 && order.Id < saved.NextOrder && _hotelOrders.TryAdd(order.Id,order) &&
                order.PersonId > 0 && order.PersonId < _nextPersonId && order.BookingId > 0 && order.BookingId < _nextBookingId &&
                order.FacilityId > 0 && order.Design is "hotel-pantry" or "hotel-lounge" or "hotel-breakfast" or "hotel-concierge" &&
                order.Status is "Traveling" or "Waiting" or "Seated" or "Preparing" or "Ready" or "Delivering" or "Completed" or "Cancelled" &&
                order.Day == (order.RequestedAt + ClockOriginSeconds)/86400 + 1 && order.RequestedAt >= 0 && order.RequestedAt <= Tick &&
                order.StartedAt >= 0 && order.StartedAt <= Tick && order.DueAt >= 0 &&
                (order.StartedAt == 0 ? order.DueAt == 0 : order.StartedAt >= order.RequestedAt && order.DueAt == order.StartedAt + BenefitDuration(order.Design)) &&
                (order.Open ? order.FinishedAt == 0 : order.FinishedAt >= order.RequestedAt && order.FinishedAt <= Tick) &&
                order.Reason is { Length: <= 500 }, "Invalid hotel service ticket.");
            bool tray = order.Design == "hotel-pantry";
            Require(order.PriceMinor == (tray ? HotelTrayPriceMinor : 0) &&
                (tray ? order.Status is not ("Traveling" or "Seated") : order.Status is not ("Preparing" or "Ready" or "Delivering") && order.TaskId == null),
                "Invalid hotel benefit terms.");
            if (order.Status == "Completed")
            {
                Require(order.StartedAt > 0 && order.FinishedAt >= order.DueAt, "Benefit completed too early.");
                if (order.Design is "hotel-breakfast" or "hotel-pantry")
                    Require(redeemed.Add((order.PersonId,order.Day,order.Design)), "Duplicate hotel meal.");
                if (tray)
                    Require(sales.Remove(order.Id,out var payment) && payment.AmountMinor == order.PriceMinor &&
                        payment.EntityId == order.FacilityId && payment.TimestampTicks == order.FinishedAt &&
                        payment.Description == $"Hotel tray #{order.Id}, guest #{order.PersonId}: delivered.",
                        "Tray payment does not match delivered order.");
            }
            if (!order.Open) continue;
            Require(_hotelOrderByGuest.TryAdd(order.PersonId,order.Id) && BookingForPerson(order.PersonId) is { Status: HotelBookingStatus.CheckedIn } stay &&
                stay.Id == order.BookingId && _people.ContainsKey(order.PersonId) && Room(order.FacilityId)?.DefinitionId == order.Design &&
                (order.Design != "hotel-breakfast" || stay.Breakfast) && (order.Design != "hotel-lounge" || stay.Club),
                "Missing service or ineligible hotel guest.");
            if (tray)
            {
                Require(_wallets.TryGetValue(order.PersonId,out var wallet) && wallet.BalanceMinor >= order.PriceMinor &&
                    (order.Status == "Waiting" ? order.StartedAt == 0 : order.StartedAt > 0) &&
                    (order.Status != "Delivering" || order.TaskId != null), "Invalid active room service order.");
                if (order.TaskId is long taskId)
                    Require(runners.Remove(taskId,out var work) && work.RoomId == BookingForPerson(order.PersonId)!.RoomId &&
                        (work.DepotRoomId == null || work.DepotRoomId == order.FacilityId), "Delivery task lost its guest or kitchen.");
            }
            else Require(OutingFor(order.PersonId) is { Purpose: "HotelService", Returning: false } trip &&
                trip.DestinationRoomId == order.FacilityId &&
                (order.Status != "Seated" || _people[order.PersonId].ActionAt == order.DueAt && order.DueAt > Tick),
                "Hotel service lost the visiting guest.");
        }
        Require(runners.Count == 0 && sales.Count == 0, "Unmatched delivery or hotel payment.");
        foreach (var site in _hotelOrders.Values.Where(o => o.Open).GroupBy(o => o.FacilityId))
            Require(site.Count(o => o.Status == "Preparing") <= 1 && site.Count(o => o.Status == "Seated") <=
                HotelCatalog.Find(site.First().Design)!.Capacity, "Hotel service over capacity.");
    }
}
