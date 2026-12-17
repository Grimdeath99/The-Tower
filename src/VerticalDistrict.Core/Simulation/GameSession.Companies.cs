using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Simulation;

/// <summary>A tower's company numbers never get reused, even after a suite is removed.</summary>
public sealed record CompanyRecord(long Id, string OfficeId, string Name, long[] LeaseIds)
{
    // Only failed legacy imports need a second spelling. It is history, never an identity key.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ConflictingLegacyName { get; init; }
    internal CompanyRecord Copy() => this with { LeaseIds = [.. LeaseIds] };
}
public sealed record CompanyDirectorySnapshot(int Version, long Seed, string Site, CompanyRecord[] Records);

public sealed partial class GameSession
{
    private readonly List<CompanyRecord> _companies = new();
    private readonly HashSet<string> _reservedNames = new(StringComparer.Ordinal);
    private readonly Dictionary<long, long> _companyByLease = new();
    private readonly Dictionary<long, long> _companyByRoom = new();
    private long _companySeed = 2407;
    public string CompanySite { get; private set; }
    public IReadOnlyList<CompanyRecord> Companies => _companies.Select(c => c.Copy()).ToArray();

    public string CompanyName(long companyId) => companyId > 0 && companyId <= _companies.Count
        ? _companies[(int)companyId - 1].Name : "";
    public string OfficeCompany(long roomId) => CompanyName(_companyByRoom.GetValueOrDefault(roomId));

    public IEnumerable<TenantContract> PreviousEmployers(long roomId, int count) =>
        _tenants.Values.Where(t => t.RoomId == roomId && t.Kind == "Office" && t.Status == TenancyStatus.Ended)
            .OrderByDescending(t => t.EndedAtTick).ThenByDescending(t => t.Id).Take(count).Select(CloneTenant);

    private bool NamingSite(string site) =>
        site == "" || Locations.Locations.Any(l => l.Id == site);

    public CommandResult SetCompanySite(string locationId)
    {
        if (!NamingSite(locationId)) return new(false, "Choose Global or a city from the list.");
        CompanySite = locationId;
        return new(true, "Naming location saved for future tenants. Existing companies keep their names.");
    }

    /// <summary>Suggestions are read-only and use neither gameplay random numbers nor the next company ID.</summary>
    public string[] SuggestCompanyNames(string officeId, string siteId, string style, int salt, int count = 6)
        => CompanyNames.Suggest(officeId, siteId, style, salt, count, _companySeed, _reservedNames);

    public string CompanyNameError(string text, long companyId = 0)
    {
        string error = CompanyNames.ValidationError(text);
        if (error.Length > 0) return error;
        string key = CompanyNames.Key(CompanyNames.Clean(text));
        return _reservedNames.Contains(key) && CompanyNames.Key(CompanyName(companyId)) != key
            ? "That name belongs to another current or former company. Try a different name." : "";
    }

    public CommandResult RenameCompany(long roomId, long companyId, string text)
    {
        if (companyId <= 0 || _companyByRoom.GetValueOrDefault(roomId) != companyId ||
            TenantFor(roomId) is not { Kind: "Office", Status: TenancyStatus.Active or TenancyStatus.Notice } tenant ||
            tenant.CompanyId != companyId)
            return new(false, "This office or its tenant changed. Select the current company and try again.");
        string problem = CompanyNameError(text, companyId);
        if (problem.Length != 0) return new(false, problem);
        var record = _companies[(int)companyId - 1];
        string name = CompanyNames.Clean(text);
        if (record.Name != name)
        {
            _reservedNames.Remove(CompanyNames.Key(record.Name));
            _reservedNames.Add(CompanyNames.Key(name));
            _companies[(int)companyId - 1] = record with { Name = name };
            Notice($"Company name updated for lease #{tenant.Id}.", "Tenancy", companyId);
        }
        return new(true, $"Company name saved as {name}.", EntityId: roomId);
    }

    private string AutomaticName(string officeId, long leaseId)
    {
        // Keep the familiar first regional example, then let Auto mix all styles.
        if (_companies.Count == 0 && CompanySite.Length > 0)
        {
            string local = CompanyNames.FirstLocal(officeId, CompanySite);
            if (CompanyNameError(local).Length == 0) return local;
        }
        int salt = unchecked((int)(leaseId * 7919 + _companies.Count * 31));
        return SuggestCompanyNames(officeId, CompanySite, "auto", salt, 1)[0];
    }

    private long AddCompany(string officeId, long leaseId, string name, string? conflict = null)
    {
        long id = _companies.Count + 1L;
        var company = new CompanyRecord(id, officeId, name, [leaseId]) { ConflictingLegacyName = conflict };
        _reservedNames.Add(CompanyNames.Key(name));
        _companies.Add(company);
        _companyByLease.Add(leaseId, id);
        return id;
    }

    private TenantContract SignCompany(RoomInstance room, TenantContract lease)
    {
        var name = AutomaticName(room.DefinitionId, lease.Id);
        long companyId = AddCompany(room.DefinitionId, lease.Id, name);
        _companyByRoom.Add(room.Id, companyId);
        return lease with { CompanyId = companyId };
    }

    private GameNotice DisplayNotice(GameNotice notice) => notice.CompanyId == 0 ? notice :
        notice with { Text = $"{CompanyName(notice.CompanyId)} · {notice.Text}" };

    public string CompanyDescription(LedgerEntry entry, bool includeName = true)
    {
        long owner = CompanyForPayment(entry);
        if (owner == 0) return entry.Description;
        string detail = entry.Description;
        // A pre-directory receipt includes its old display name. Replace just
        // that prefix for display without rewriting the signed ledger entry.
        if (entry.CompanyId == 0 && detail.LastIndexOf(" · tenant #", StringComparison.Ordinal) is > 0 and var split)
            detail = detail[(split + 3)..];
        return includeName ? $"{CompanyName(owner)} · {detail}" : detail;
    }

    private long CompanyForPayment(LedgerEntry entry)
    {
        if (entry.Category != "Lease.Office") return 0;
        if (entry.CompanyId > 0) return entry.CompanyId;
        return _companyByLease.GetValueOrDefault(LegacyLeaseNumber(entry.Description));
    }

    // Only legacy transactions use this adapter. New postings reference the directory by ID.
    private static long LegacyLeaseNumber(string description)
    {
        const string marker = "tenant #";
        int start = description.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (start < 0) return 0;
        var suffix = description.AsSpan(start + marker.Length);
        int length = suffix.IndexOfAny(' ', ',');
        return length > 0 && long.TryParse(suffix[..length], out long id) ? id : 0;
    }
}
