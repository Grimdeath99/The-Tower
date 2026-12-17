namespace VerticalDistrict.Core.Simulation;

/// <summary>Next offer on the simulation clock, at the current market and service conditions.</summary>
public readonly record struct OfficeQuote(int Chance, long DueTick, string Reason);

public sealed partial class GameSession
{
    // Catalogue presets round once to whole dollars. Custom asks never pass through this function.
    public static long OfficePreset(long baseMinor, int percent)
        => percent == 100 ? baseMinor : checked((baseMinor * percent + 5000) / 10000 * 100);

    // Prices are in cents. Interpolate time and willingness, never the agreed rent.
    // Inputs are bounded by the catalogue anchors even when the ask is long.MaxValue.
    private static long Between(long x, long left, long right, long a, long b)
    {
        if (x <= left) return a;
        if (x >= right) return b;
        return ((right - x) * a + (x - left) * b + (right - left) / 2) / (right - left);
    }

    private static long SearchTime(OfficeDefinition design, long ask)
    {
        long seconds = design.SearchHours * 3600L, price = design.PriceMinor;
        if (ask == price) return seconds;
        long low = OfficePreset(price, 80), high = OfficePreset(price, 120);
        if (ask <= low) return Between(ask, 0, low, seconds / 4, seconds / 2);
        if (ask < price) return Between(ask, low, price, seconds / 2, seconds);
        if (ask <= high) return Between(ask, price, high, seconds, seconds * 2);
        // Continue the slope from 2x duration at premium to 6x at twice base, up to 10x.
        return Between(ask, high, 4 * price - high, seconds * 2, seconds * 10);
    }

    private static int OfficeWillingness(OfficeDefinition design, long ask, bool renewing)
    {
        long price = design.PriceMinor, high = OfficePreset(price, 120);
        if (!renewing) return (int)Between(ask, high, price * 2, 100, 0);
        if (ask <= price) return (int)Between(ask, OfficePreset(price, 80), price, 100, 90);
        if (ask <= high) return (int)Between(ask, price, high, 90, 30);
        // After the premium anchor keep the same decline, to zero at about 130%.
        return (int)Between(ask, high, high + (high - price) / 2, 30, 0);
    }

    private long StandardOfficeDue(TenantContract? lease)
    {
        // Standard applications are checked every minute from 08:00 through 08:59.
        long next = Tick + 60 - Tick % 60;
        long start = ((lease?.RenewalDay ?? Day) - 1) * 86400 + 8 * 3600 - ClockOriginSeconds;
        return next >= start + 3600 ? start + 86400 : Math.Max(start, next);
    }

    private long OfficeSearchDue(OfficeState state, long ask)
    {
        long remaining = SearchTime(state.Design, ask) - state.SearchSeconds;
        // An offer already mature after a price cut is tried on the next market minute.
        return Tick + (remaining > 0 ? remaining : 60 - Tick % 60);
    }

    /// <summary>Pure preview. A paused listing's due date assumes the manager reopens it now.</summary>
    public OfficeQuote OfficeProspect(long roomId, long askMinor)
    {
        if (askMinor < 0 || Room(roomId) is not { } room || OperationFor(roomId) is not { } op
            || Rules.For(room.DefinitionId) is not { Model: "Office" } rule)
            return new(0, Tick, "Invalid office or amount.");

        var state = _offices.GetValueOrDefault(roomId);
        var tenant = state == null ? TenantFor(roomId) : _tenants.GetValueOrDefault(state.TenantId);
        var lease = tenant?.Status == TenancyStatus.Departing ? null : tenant;
        long due = state == null ? StandardOfficeDue(lease) :
            lease == null ? OfficeSearchDue(state, askMinor) : state.RenewalTick;
        if (!op.Open) return new(0, due, lease == null ? "Listing paused while closed." : "Office closed.");
        if (!Ready(room, op, rule, false)) return new(0, due, "Restore access and services.");
        if (lease == null && (_nextPersonId > long.MaxValue - rule.Capacity || _nextTenantId == long.MaxValue))
            return new(0, due, "No new contracts available.");
        if (state == null ? !CanAffordContract("Office", askMinor) : !CompanyBudget(state.Design, askMinor))
            return new(0, due, "Above the company budget.");
        var market = AssessDemand(roomId, askMinor);
        if (market.Score < Rules.Management.MinContractDemand) return new(0, due, "Local demand is too low.");

        // Standard offices keep their existing deterministic affordability and demand rules.
        int chance = state == null ? 100 : OfficeWillingness(state.Design, askMinor, lease != null);
        if (lease != null && state != null)
            chance = Math.Max(0, chance - Math.Max(0, 75 - market.Satisfaction));
        string reason = chance == 0 ? "No acceptance at this rate." :
            tenant?.Status == TenancyStatus.Departing ? "Search starts after move-out." :
            state != null && lease != null && market.Satisfaction < 75 ? "Reduced by tenant satisfaction." : "";
        return new(chance, due, reason);
    }
}
