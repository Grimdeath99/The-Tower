using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Simulation;

public sealed record HotelNight(long Day, int Rooms, int Sold, int Guests, long EarnedMinor, long AncillaryMinor,
    int Arrivals, long WaitSeconds, int LateReleases)
{
    [JsonIgnore] public decimal? Occupancy => Rooms == 0 ? null : 100m * Sold / Rooms;
    [JsonIgnore] public decimal? AverageRateMinor => Sold == 0 ? null : (decimal)EarnedMinor / Sold;
    [JsonIgnore] public decimal? RevParMinor => Rooms == 0 ? null : (decimal)EarnedMinor / Rooms;
    [JsonIgnore] public decimal? AverageWaitMinutes => Arrivals == 0 ? null : WaitSeconds / (60m * Arrivals);
}

public sealed partial class GameSession
{
    private readonly List<HotelNight> _hotelNights = new();

    // Snapshot one night at midnight. Cash is posted once by CheckInHotel. These rows
    // are a reporting projection and never write a transaction or charge a guest.
    private HotelNight ReadHotelNight(long day)
    {
        var units = World.Rooms.Where(room => Rules.For(room.DefinitionId)?.Model == "Hotel").ToArray();
        // Prepaid cash is retained on early departure. Only the party still assigned
        // overnight earns that room-night. A same-day resale cannot double the unit.
        long midnight = HotelClock(day + 1,0);
        var paid = _hotelBookings.Values.Where(b => b.Status is HotelBookingStatus.CheckedIn or HotelBookingStatus.CheckedOut &&
                b.CheckedInAt < midnight && FirstNight(b) <= day && day < FirstNight(b) + b.Nights &&
                (b.Status == HotelBookingStatus.CheckedIn || b.FinishedAt >= midnight))
            .GroupBy(b => b.RoomId).Select(g => g.MaxBy(b => (b.CheckedInAt,b.Id))!).ToArray();
        var sold = paid.Select(b => b.RoomId).ToHashSet();
        int inventory = units.Count(r => sold.Contains(r.Id) || HotelStateFor(r.Id) is HotelReadiness.Available or HotelReadiness.Reserved);
        var arrivals = paid.Where(b => FirstNight(b) == day).ToArray();
        long wait = arrivals.Sum(b => b.Plan?.WaitSeconds ?? Math.Max(0,b.CheckedInAt - b.ReservedAt));
        int late = _serviceTasks.Values.Count(task => task.Status == ServiceTaskStatus.Completed &&
            task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance &&
            task.CreatedTick <= HotelClock(day,14) && task.FinishedTick > HotelClock(day,14) &&
            (task.FinishedTick + ClockOriginSeconds) / 86400 + 1 == day &&
            units.Any(room => room.Id == task.RoomId));
        long ancillary = _hotelOrders.Values.Where(o => o.Status == "Completed" &&
            (o.FinishedAt + ClockOriginSeconds) / 86400 + 1 == day).Sum(o => o.PriceMinor);
        return new(day,inventory,sold.Count,paid.Sum(b => b.PartySize),paid.Sum(b => b.AgreedNightlyPriceMinor),
            ancillary,arrivals.Length,wait,late);
    }

    private void CloseHotelNight()
    {
        if (_hotelNights.Count == 0 && !World.Rooms.Any(r => Rules.For(r.DefinitionId)?.Model == "Hotel")) return;
        _hotelNights.Add(ReadHotelNight(Day - 1));
        if (_hotelNights.Count > 30) _hotelNights.RemoveAt(0);
    }

    private void RestoreHotelNights(HotelNight[]? history)
    {
        if (history == null) return;
        Require(history.Length is > 0 and <= 30, "Invalid hotel reporting period.");
        foreach (var row in history)
        {
            Require(row != null && row.Day >= 1 && row.Day < Day && (_hotelNights.Count == 0 || _hotelNights[^1].Day+1 == row.Day)
                && row.Rooms is >= 0 and <= 100000 && row.Sold >= 0 && row.Sold <= row.Rooms &&
                row.Guests >= row.Sold && row.Guests <= row.Sold * 6 && row.Arrivals >= 0 && row.Arrivals <= row.Sold &&
                row.WaitSeconds >= 0 && row.WaitSeconds <= 86400L * row.Arrivals && row.LateReleases >= 0 &&
                row.EarnedMinor >= 0 && row.EarnedMinor <= WalletTuning.MaxBudgetMinor * (long)row.Sold &&
                row.AncillaryMinor is >= 0 and <= 100000000000000L, "Invalid hotel night totals.");
            _hotelNights.Add(row!);
        }
        Require(_hotelNights[^1].Day == Day-1,"Hotel reporting dates are out of sequence.");
    }

    public HotelNight HotelPerformance(int days = 0)
    {
        if (days == 0) return ReadHotelNight(Day);
        if (days < 1 || days > 30) throw new ArgumentOutOfRangeException(nameof(days));
        var rows = _hotelNights.TakeLast(days).ToArray();
        return new(rows.FirstOrDefault()?.Day ?? Day,rows.Sum(n => n.Rooms),rows.Sum(n => n.Sold),rows.Sum(n => n.Guests),
            rows.Sum(n => n.EarnedMinor),rows.Sum(n => n.AncillaryMinor),rows.Sum(n => n.Arrivals),
            rows.Sum(n => n.WaitSeconds),rows.Sum(n => n.LateReleases));
    }
}
