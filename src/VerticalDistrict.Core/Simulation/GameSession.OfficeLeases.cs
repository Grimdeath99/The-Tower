using System.Text.Json;

namespace VerticalDistrict.Core.Simulation;

// The tenant and the operating ledger remain authoritative. These are only the
// extra clocks and measurements needed by a multi-level workplace.
public sealed record OfficeCounters
{
    public int Trips { get; set; }
    public int Late { get; set; }
    public int Missed { get; set; }
    public int WaitSeconds { get; set; }
}

public sealed record OfficeState(long RoomId, long BuiltAt)
{
    internal OfficeDefinition Design { get; set; } = null!;
    public int Commuters { get; set; }
    public long TenantId { get; set; }
    public string Company { get; set; } = "";
    public long SearchSeconds { get; set; }
    public long VacantSeconds { get; set; }
    public long RenewalTick { get; set; }
    public long AccountedAt { get; set; }
    public long RentFraction { get; set; }
    public int[] Arrivals { get; set; } = new int[24];
    public OfficeCounters[] Levels { get; set; } = [];
    internal OfficeState Copy() => this with { Arrivals = [.. Arrivals], Levels = Levels.Select(l => l with { }).ToArray() };
}

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, OfficeState> _offices = new();
    private static readonly Lazy<Dictionary<string, Dictionary<string, string[]>>> Employers = new(() =>
    {
        using var stream = typeof(GameSession).Assembly.GetManifestResourceStream("VerticalDistrict.Offices.Companies.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(stream)!;
    });
    private void AddOffice(RoomInstance room, OfficeDefinition design) =>
        _offices.Add(room.Id, new(room.Id, Tick) { Design = design, Levels = Enumerable.Range(0, design.Height).Select(_ => new OfficeCounters()).ToArray() });
    public bool OfficeFitting(long roomId) => _offices.TryGetValue(roomId, out var s) && Tick - s.BuiltAt < 60;
    public string OfficeCompany(long roomId) => _offices.GetValueOrDefault(roomId)?.Company ?? "";
    private string NextCompany(OfficeDefinition design, long roomId, long id)
    {
        var names = Employers.Value[design.PackId];
        var used = _offices.Values.Select(s => s.Company).ToHashSet();
        var pool = names["global"];
        string[] local = _tenants.Values.Any(t => t.RoomId == roomId && t.Id != id)
            ? [] : names.GetValueOrDefault(LocationId) ?? [];
        // Prefer a local employer for the first letting. Keep concurrent copies distinct.
        var candidates = local.Concat(Enumerable.Range(0, pool.Length).Select(i => pool[(i + (id - 1) % pool.Length) % pool.Length]));
        return candidates.FirstOrDefault(name => !used.Contains(name)) ?? $"{pool[id % pool.Length]} #{id}";
    }

    public static long OfficeAskingMinor(OfficeDefinition design, int percent)
        => (design.PriceMinor / 100 * percent + 50) / 100 * 100;
    private static int OfficeTier(OfficeDefinition d, long price) => price == d.PriceMinor ? 100 :
        price == OfficeAskingMinor(d, 80) ? 80 : price == OfficeAskingMinor(d, 120) ? 120 : 0;
    private static long SearchTime(OfficeDefinition d, int tier) => d.SearchHours * (tier switch { 80 => 1800, 120 => 7200, _ => 3600 });
    private bool CompanyBudget(OfficeDefinition d, long price)
        => price <= Math.Max(CurrentTuning.CompanyRentLimitMinor, d.Capacity * 4800L);
    public CommandResult SetOfficeAsk(long roomId, int percent)
    {
        if (percent is not (80 or 100 or 120) || Room(roomId) is not { } room || OfficeCatalog.Find(room.DefinitionId) is not { } d)
            return new(false, "Select a large office and choose 80%, 100% or 120%.");
        return SetPrice(roomId, OfficeAskingMinor(d, percent));
    }

    private void AdvanceOffices()
    {
        if (_offices.Count == 0) return;
        bool midnight = (Tick + ClockOriginSeconds) % 86400 == 0;
        foreach (var s in _offices.Values)
        {
            if (midnight)
            {
                s.Commuters = 0;
                Array.Clear(s.Arrivals);
                for (int i = 0; i < s.Levels.Length; i++) s.Levels[i] = new();
            }
            if (s.TenantId == 0)
            {
                s.VacantSeconds++;
                var op = _operations[s.RoomId];
                if (!op.Open) continue;
                var d = s.Design;
                long wait = SearchTime(d, OfficeTier(d, op.PriceMinor));
                // Listing begins during fit-out. A cheaper offer keeps elapsed search
                // time, but no rent accrues until this tick actually finds a tenant.
                if (++s.SearchSeconds < wait || (s.SearchSeconds > wait && Tick % 60 != 0)) continue;
                var room = Room(s.RoomId)!;
                if (MarketReady(room, d, op))
                    OfferLease(room, op, "Office", d.Capacity, office: d);
                continue;
            }
            var tenant = _tenants[s.TenantId];
            if (tenant.Status == TenancyStatus.Departing) { s.VacantSeconds++; continue; }
            if (midnight || (s.RenewalTick - Tick) % 3600 == 0 || Tick >= s.RenewalTick)
            {
                if (!SettleOffice(s, tenant)) continue;
                if (Tick >= s.RenewalTick) RenewOffice(s, _tenants[s.TenantId]);
            }
        }
    }

    private bool MarketReady(RoomInstance room, OfficeDefinition d, RoomOperation op) =>
        !OfficeFitting(room.Id) && CompanyBudget(d, op.PriceMinor) && Ready(room, op, Rules.For(d.Id)!, false)
        && DemandFor(room.Id).Score >= Rules.Management.MinContractDemand;

    private void StartOffice(OfficeDefinition d, TenantContract tenant)
    {
        var s = _offices[tenant.RoomId];
        s.Company = NextCompany(d, tenant.RoomId, tenant.Id);
        s.TenantId = tenant.Id;
        s.SearchSeconds = 0;
        s.RenewalTick = Tick + d.TermDays * 86400L;
        s.AccountedAt = Tick;
        Notice($"{s.Company} signed a {d.TermDays}-day lease for {d.Name} #{s.RoomId}.", "Tenancy");
    }

    private void RenewOffice(OfficeState s, TenantContract tenant)
    {
        var room = Room(s.RoomId)!;
        var d = OfficeCatalog.Find(room.DefinitionId)!;
        var op = _operations[s.RoomId];
        int tier = OfficeTier(d, op.PriceMinor);
        int chance = (tier switch { 80 => 100, 100 => 90, _ => 30 }) - Math.Max(0, 75 - DemandFor(room.Id).Satisfaction);
        // Stable across save/load and unrelated customer demand rolls.
        long roll = ((tenant.Id % 100) * 47 + (tenant.RenewalDay % 100) * 31 + (room.Id % 100) * 13) % 100;
        if (!MarketReady(room, d, op) || roll >= chance)
        {
            RequestTenantDeparture(tenant, "The company declined the proposed price or working conditions.");
            return;
        }
        s.RenewalTick = Tick + d.TermDays * 86400L;
        _tenants[tenant.Id] = tenant with { AgreedRentMinor = op.PriceMinor, RenewalDay = Day + d.TermDays, LastReviewDay = Day };
        Notice($"{s.Company} renewed #{s.RoomId} for {d.TermDays} days.", "Tenancy");
    }

    // One whole-suite rate, in cent-seconds. Carry sub-cent balances across
    // settlements, including the short periods ending at midnight/renewal.
    private long AccruedOffice(OfficeState s, TenantContract tenant)
        => checked(s.RentFraction + (Tick - s.AccountedAt) * tenant.AgreedRentMinor);
    private bool SettleOffice(OfficeState s, TenantContract tenant)
    {
        long accrued = AccruedOffice(s, tenant);
        long amount = accrued / 86400;
        if (amount > 0)
        {
            if (!Post(s.RoomId, amount, "Lease.Office", $"{s.Company} · tenant #{tenant.Id}, agreed rent through tick {Tick}.")) return false;
            _tenants[tenant.Id] = tenant with { LastPaidDay = Day };
            SetOp(_operations[s.RoomId] with { LastRentDay = Day });
        }
        s.RentFraction = accrued % 86400;
        s.AccountedAt = Tick;
        return true;
    }

    private static void ClearOfficeLease(OfficeState s)
    {
        s.TenantId = s.RenewalTick = s.AccountedAt = s.SearchSeconds = 0;
        s.Company = "";
    }
}
