using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private void RestorePrestige(PrestigeSave? state, bool present)
    {
        if (state == null)
        {
            Require(!present, "Missing prestige evidence.");
            // The previous host stored a construction rank but no qualifying days.
            // Retain already-installed rooms, start credit on the next whole day.
            _prestige.SkipThrough = checked((int)(_billing.LastSettledDay + (Tick > _billing.LastSettledTick ? 1 : 0)));
            foreach (var j in Transport.Journeys.Where(j => j.State is JourneyState.Walking or JourneyState.Riding or JourneyState.Waiting))
                StartPrestigeTrip(j.PersonId, 0, 0);
            return;
        }

        if (state is not { Version: 2, Career: { } p, Hotel: { } hotel, Events: { } events })
            throw new SaveValidationException("Invalid prestige checkpoint.");
        if (p.Days == null || p.Awards == null || p.Active == null || p.GuestWaits == null || p.GuestRatings == null || p.Ratings == null)
            throw new SaveValidationException("Incomplete career evidence.");
        Require(p.Site is { Valid: true } && World.Floors.All(f => f >= -p.Site.BasementLevels && f < p.Site.HeightLimit),
            "Invalid career site or floors outside the site limits.");
        Require(p.Rank >= 1 && p.Rank <= World.Rank && p.Goal is >= 5 and <= 7 && p.LossDays is >= 0 and <= 2 &&
            p.Difficulty is "Standard" or "Relaxed" or "Expert" && p.SkipThrough >= 0 && p.SkipThrough <= Day &&
            p.Attempts >= 0 && (p.Attempts == 0) == (p.LastAttempt == null), "Invalid career settings.");
        Require(p.Awards.Count == p.Rank - 1, "Missing promotion history.");
        int earliest = p.SkipThrough;
        for (int i = 0; i < p.Awards.Count; i++)
        {
            var a = p.Awards[i] ?? throw new SaveValidationException("Invalid award.");
            Require(a.Rank == i + 2 && a.Day >= earliest + Rules.Promotions[i].Days && a.Day <= _billing.LastSettledDay,
                "Invalid award date or order.");
            earliest = a.Day;
        }
        if (p.LastAttempt is { } attempt)
            Require(p.Rank >= 6 && attempt.Tick >= 0 && attempt.Tick <= Tick && attempt.Issues != null &&
                !attempt.Issues.Any(string.IsNullOrWhiteSpace) && (p.Rank == 7) == (attempt.Issues.Length == 0),
                "Invalid final assessment.");
        else Require(p.Rank < 7, "Missing final assessment.");
        static bool Totals(int requests, int arrived, int lifts, long wait, int guest, int served, int guestLifts) =>
            requests >= arrived && arrived >= lifts && lifts >= guestLifts && guestLifts >= 0 && wait >= 0 &&
            guest >= served && served >= guestLifts && guest <= requests && served <= arrived &&
            guest - served <= requests - arrived && (lifts > 0 || wait == 0);
        Require(Totals(p.Requests, p.Arrived, p.LiftTrips, p.WaitSeconds, p.GuestRequests, p.GuestArrived, p.GuestWaits.Count) &&
            p.GuestWaits.All(w => w >= 0 && w <= Tick) && p.GuestWaits.Sum(w => (long)w) <= p.WaitSeconds &&
            p.Ratings.All(kv => kv.Key > 0 && kv.Key < _nextPersonId && kv.Value is >= 0 and <= 100) &&
            p.GuestRatings.All(kv => p.Ratings.ContainsKey(kv.Key) && kv.Value is >= 0 and <= 100), "Invalid open day evidence.");
        foreach (var (id, baseline) in p.Active)
        {
            var j = Transport.JourneyFor(id);
            Require(baseline != null && j != null && j.State is JourneyState.Riding or JourneyState.Walking or JourneyState.Waiting &&
                baseline.InitialWait >= 0 && baseline.InitialWait <= j.TotalWaitTicks && baseline.InitialRides >= 0 &&
                baseline.InitialRides <= j.TransferCount + 1, "Invalid in-flight trip.");
        }
        Require(p.Days.Count == Math.Clamp(_billing.LastSettledDay - p.SkipThrough, 0, 14), "Missing settlement history.");
        var markets = InternationalMarkets();
        var seen = new HashSet<long>();
        long expected = _billing.LastSettledDay - p.Days.Count;
        foreach (var row in p.Days)
        {
            if (row == null || row.Hotel == null || row.Events == null) throw new SaveValidationException("Incomplete daily evidence.");
            Require(row.Day == ++expected && row.Members >= 0 && row.BedsLastWeek >= 0 &&
                row.RatingCount >= row.GuestCount && row.GuestCount >= 0 && row.RatingTotal >= 0 &&
                row.RatingTotal <= row.RatingCount * 100L && row.GuestRatingTotal >= 0 && row.GuestRatingTotal <= row.GuestCount * 100L &&
                row.GuestP90 >= 0 && row.GuestP90 <= row.WaitSeconds && (row.GuestLiftTrips != 0 || row.GuestP90 == 0) &&
                Totals(row.Requests, row.Arrived, row.LiftTrips, row.WaitSeconds, row.GuestRequests, row.GuestArrived, row.GuestLiftTrips) &&
                _reports.Any(r => r.Day == row.Day && r.ProfitMinor == row.Profit), "Invalid settled prestige metrics.");
            row.Events.Validate(row.Day, markets);
            row.Hotel.Validate();
            Require(row.Hotel.CompletedStays.All(seen.Add), "A completed stay was replayed.");
        }
        events.Validate();
        hotel.Validate();
        _prestige = p;
        _prestigeEvents = events;
        _prestigeHotel = hotel;
        ValidateShowcases();
    }
}
