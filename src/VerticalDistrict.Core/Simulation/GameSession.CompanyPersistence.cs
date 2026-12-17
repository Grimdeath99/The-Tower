using System.Text.Json;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private CompanyDirectorySnapshot CaptureCompanies() =>
        new(1, _companySeed, CompanySite, _companies.Select(c => c.Copy()).ToArray());

    // Restore into the new, unpublished session. Never add applicants or advance
    // the naming sequence while reconnecting already-issued company numbers.
    private void RestoreCompanyDirectory(CompanyDirectorySnapshot? directory)
    {
        if (directory == null) return;
        Require(directory.Version == 1 && NamingSite(directory.Site) && directory.Records != null,
            "Unsupported or incomplete company directory.");
        _companySeed = directory.Seed;
        CompanySite = directory.Site;
        foreach (var record in directory.Records)
        {
            Require(record != null && record.Id == _companies.Count + 1L &&
                !string.IsNullOrEmpty(record.OfficeId) && Rules.For(record.OfficeId)?.Model == "Office"
                && record.LeaseIds is { Length: > 0 } && record.ConflictingLegacyName is not { Length: > 4096 }
                && CompanyNames.ValidationError(record.Name).Length == 0 && record.Name == CompanyNames.Clean(record.Name)
                && _reservedNames.Add(CompanyNames.Key(record.Name)), "Invalid or duplicate company record.");
            foreach (long leaseId in record.LeaseIds)
                Require(leaseId > 0 && _companyByLease.TryAdd(leaseId, record.Id), "A lease has two company owners.");
            _companies.Add(record.Copy());
        }
    }

    private void ConnectCompanies(SessionSnapshot save)
    {
        bool legacy = save.Companies == null;
        if (legacy)
        {
            Require(_tenants.Values.All(t => t.CompanyId == 0) && World.Ledger.All(e => e.CompanyId == 0) &&
                _notices.All(n => n.CompanyId == 0), "Company references require a directory.");
            ImportCompanies(save.Offices);
        }
        else Require(save.Offices == null || save.Offices.All(s => s != null && s.Company == null),
            "An office stores a second copy of its company name.");
        Require(_companyByLease.Keys.All(id => id < _nextTenantId), "Company references a future lease.");
        foreach (var tenant in _tenants.Values)
        {
            if (tenant.Kind != "Office")
            {
                Require(tenant.CompanyId == 0 && !_companyByLease.ContainsKey(tenant.Id),
                    "A household cannot own an office company record.");
                continue;
            }
            Require(tenant.CompanyId > 0 && _companyByLease.GetValueOrDefault(tenant.Id) == tenant.CompanyId &&
                _companies[(int)tenant.CompanyId - 1].OfficeId == Room(tenant.RoomId)!.DefinitionId,
                "The office lease and company directory disagree.");
            if (tenant.Status != TenancyStatus.Ended)
                Require(_companyByRoom.TryAdd(tenant.RoomId, tenant.CompanyId), "Two employers occupy one suite.");
        }
        foreach (var entry in World.Ledger)
            if (entry.CompanyId != 0)
                Require(entry.Category == "Lease.Office" && entry.CompanyId > 0 &&
                    _companyByLease.GetValueOrDefault(LegacyLeaseNumber(entry.Description)) == entry.CompanyId,
                    "Office receipt and company owner disagree.");
        Require(_notices.All(n => n.CompanyId >= 0 && n.CompanyId <= _companies.Count), "Unknown company in notice.");
    }

    private static readonly Lazy<string[]> OriginalCompanies = new(() =>
    {
        using var stream = typeof(GameSession).Assembly.GetManifestResourceStream("VerticalDistrict.LegacyCompanies.json")!;
        using var catalog = JsonDocument.Parse(stream);
        return catalog.RootElement.EnumerateArray().Select(e => e.GetProperty("Name").GetString()!).ToArray();
    });

    private static string LegacySmallCompany(long leaseId)
    {
        var list = OriginalCompanies.Value;
        var name = list[(leaseId - 1) % list.Length];
        long branch = (leaseId - 1) / list.Length;
        return branch == 0 ? name : $"{name} {branch + 1}";
    }

    private void ImportCompanies(OfficeState[]? offices)
    {
        var savedNames = new Dictionary<long, string>();
        foreach (var state in offices ?? [])
        {
            Require(state != null, "Missing office state.");
            if (state.TenantId > 0)
                Require(savedNames.TryAdd(state.TenantId, state.Company ?? ""), "Duplicate office lease.");
        }
        // Older large offices stored a name only on the occupied suite. Recover
        // departed firms from their receipts where one was issued.
        foreach (var entry in World.Ledger)
        {
            if (entry.Category != "Lease.Office") continue;
            int split = entry.Description.LastIndexOf(" · tenant #", StringComparison.Ordinal);
            if (split > 0 && LegacyLeaseNumber(entry.Description) is > 0 and var id)
                savedNames.TryAdd(id, entry.Description[..split]);
        }
        var leases = _tenants.Values.Where(t => t.Kind == "Office").ToArray();
        // Reserve all valid spellings first. A replacement for a bad name must
        // never displace a valid name later in the migration.
        var imports = new List<(TenantContract Lease, string Office, string Raw, bool Accepted)>();
        foreach (var lease in leases)
        {
            string office = Room(lease.RoomId)!.DefinitionId;
            string raw = savedNames.GetValueOrDefault(lease.Id) ?? LegacySmallCompany(lease.Id);
            Require(raw.Length <= 4096, "Legacy company label exceeds the history limit.");
            bool accepted = CompanyNames.ValidationError(raw).Length == 0 && _reservedNames.Add(CompanyNames.Key(raw));
            imports.Add((lease, office, raw, accepted));
        }
        foreach (var (lease, office, raw, accepted) in imports)
        {
            string name = accepted ? CompanyNames.Clean(raw) : AutomaticName(office, lease.Id);
            long id = AddCompany(office, lease.Id, name, accepted ? null : raw);
            _tenants[lease.Id] = lease with { CompanyId = id };
            if (!accepted) Notice($"Lease #{lease.Id} had an invalid or duplicate name. The original is in migration history.",
                "Migration", id);
        }
    }
}
