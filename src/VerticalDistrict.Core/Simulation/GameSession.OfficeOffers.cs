using System.Globalization;
using System.Text.RegularExpressions;

namespace VerticalDistrict.Core.Simulation;

/// <summary>One read-only offer per built office. The session, time and terms are part of
/// record equality so a form cannot be replayed against a different tower or agreement.</summary>
public sealed record OfficeOffer
{
    internal GameSession Source { get; }
    internal long CapturedTick { get; }
    internal RoomOperation Operation { get; }
    internal TenancyStatus? Tenancy { get; }
    public long RoomId => Operation.RoomId;
    public string DefinitionId { get; }
    public string Name { get; }
    public int X { get; }
    public int Floor { get; }
    public long? TenantId { get; }
    public string Company { get; }
    public long BaseMinor { get; }
    public long AskingMinor => Operation.PriceMinor;
    public long? SignedMinor { get; }
    public bool IsLeased => SignedMinor.HasValue;
    public bool Editable { get; }
    public long DueTick { get; }
    public int Chance { get; }
    public string Reason { get; }

    internal OfficeOffer(GameSession session, RoomInstance room, BusinessRule rule, RoomOperation op, TenantContract? tenant)
    {
        Source = session;
        CapturedTick = session.Tick;
        Operation = op;
        Tenancy = tenant?.Status;
        DefinitionId = room.DefinitionId;
        Name = session.World.Catalog.Get(DefinitionId).Name;
        X = room.X;
        Floor = room.Floor;
        TenantId = tenant?.Id;
        Company = "";
        if (tenant is { Status: TenancyStatus.Active or TenancyStatus.Notice })
        {
            Company = session.CompanyName(tenant.CompanyId);
            SignedMinor = tenant.AgreedRentMinor;
        }
        BaseMinor = rule.PriceMinor;
        Editable = session.RoomEdits(room.Id).Contains(RoomEdit.Price);
        var quote = session.OfficeProspect(room.Id, op.PriceMinor);
        DueTick = quote.DueTick;
        Chance = quote.Chance;
        Reason = Editable ? quote.Reason : "Rent editing is unavailable for this office.";
    }
}

public sealed partial class GameSession
{
    // Alerts refresh during play. Locate the next lease from its saved clock without
    // assessing demand or rebuilding the entire offer editor for every tick.
    public OfficeOffer? NextOfficeRenewal()
    {
        var next = _tenants.Values.Where(t => t.Kind == "Office" && t.Status is TenancyStatus.Active or TenancyStatus.Notice)
            .MinBy(t => (_offices.TryGetValue(t.RoomId, out var state) ? state.RenewalTick : StandardOfficeDue(t), t.RoomId));
        if (next == null || Room(next.RoomId) is not { } room) return null;
        return new(this, room, Rules.For(room.DefinitionId)!, _operations[room.Id], next);
    }

    /// <summary>Read the whole tower, independent of the directory filter or selected floor.</summary>
    public IReadOnlyList<OfficeOffer> OfficeOffers()
    {
        var tenants = _tenants.Values.Where(t => t.Kind == "Office" && t.Status != TenancyStatus.Ended)
            .ToDictionary(t => t.RoomId);
        var offers = new List<OfficeOffer>();
        // World.Rooms contains the parent placements, never the individual cells of a suite.
        foreach (var room in World.Rooms)
        {
            if (Rules.For(room.DefinitionId) is not { Model: "Office" } rule ||
                !_operations.TryGetValue(room.Id, out var op)) continue;
            offers.Add(new(this, room, rule, op, tenants.GetValueOrDefault(room.Id)));
        }
        return offers.OrderByDescending(row => row.IsLeased).ThenBy(row => row.DueTick)
            .ThenBy(row => row.RoomId).ToArray();
    }

    public static bool TryParseOfficeRent(string? text, out long minor)
    {
        minor = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string amount = text.Trim();
        if (amount.StartsWith('$')) amount = amount[1..];
        // The numeric parser alone would accept misplaced commas or round extra digits.
        if (!Regex.IsMatch(amount, @"\A(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)(?:\.[0-9]{1,2})?\z")
            || !decimal.TryParse(amount, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out decimal dollars)
            || dollars > long.MaxValue / 100m) return false;
        minor = (long)(dollars * 100m);
        return true;
    }

    /// <summary>Validate the complete preview on the simulation thread before committing any prices.</summary>
    public CommandResult ApplyOfficeOffer(IReadOnlyList<OfficeOffer> snapshot, long roomId, long askMinor, bool allOfType)
    {
        if (askMinor < 0) return new(false, "Enter a daily offer of $0 or more.");
        var selected = snapshot.FirstOrDefault(row => row.RoomId == roomId);
        if (selected == null || selected.Source != this)
            return new(false, "Select an office in this tower.");
        bool InScope(OfficeOffer row) => allOfType ? row.DefinitionId == selected.DefinitionId : row.RoomId == roomId;
        var preview = snapshot.Where(InScope).Distinct().OrderBy(row => row.RoomId);
        var targets = OfficeOffers().Where(InScope).OrderBy(row => row.RoomId).ToArray();
        if (!preview.SequenceEqual(targets) || targets.Any(row => !row.Editable))
            return new(false, "The offices or lease terms changed. Review the refreshed offers. No prices changed.");

        // Every target is now a live, price-editable office. Only change the proposed rent.
        foreach (var row in targets)
            if (row.AskingMinor != askMinor)
                SetOp(row.Operation with { PriceMinor = askMinor });
        string unit = targets.Length == 1 ? "office" : "offices";
        return new(true, FormattableString.Invariant($"Daily offer of ${askMinor / 100m:N2} saved for {targets.Length} {unit}."),
            EntityId: roomId);
    }
}
