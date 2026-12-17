using System.Globalization;
using System.Text;
using System.Text.Json;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Pure name generation. The caller owns the directory, seed and preview page.</summary>
public static class CompanyNames
{
    public const int Limit = 40;

    // Keep display spelling (including combining marks). Trim and fold space
    // separators only, so validation still sees tabs, newlines and format controls.
    public static string Clean(string text)
    {
        var result = new StringBuilder();
        bool space = false;
        foreach (char c in text ?? "")
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator)
            {
                space = result.Length > 0;
                continue;
            }
            if (space) result.Append(' ');
            result.Append(c);
            space = false;
        }
        return result.ToString();
    }

    public static string ValidationError(string text)
    {
        var name = Clean(text);
        if (name.Length == 0) return "Enter a company name.";
        int length = 0;
        bool hasText = false;
        for (int i = 0; i < name.Length;)
        {
            if (!Rune.TryGetRuneAt(name, i, out var r) || Rune.GetUnicodeCategory(r) is
                UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or
                UnicodeCategory.ParagraphSeparator || r.Value is 0x034F or 0x115F or 0x1160 or 0x3164 or 0xFFA0)
                return "Remove invisible characters, line breaks or control codes.";
            if (++length > Limit) return $"Use {Limit} characters or fewer.";
            hasText |= Rune.IsLetter(r) || Rune.IsNumber(r);
            i += r.Utf16SequenceLength;
        }
        return hasText ? "" : "Include at least one letter or number.";
    }

    public static string Key(string name)
    {
        var result = new StringBuilder();
        foreach (var r in (name ?? "").EnumerateRunes())
            if (Rune.IsLetter(r) || Rune.IsNumber(r) ||
                Rune.GetUnicodeCategory(r) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark)
                result.Append(Rune.ToLowerInvariant(r));
        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    // The CSV contains finished names. Recognize multi-word endings as a unit
    // when deriving an industry's vocabulary and the place names for each city.
    private static readonly string[] CompoundEndings = (
        "Business Services|Tax Services|Audit Partners|Tax Advisors|Evening Post|Architects Group|Design Partners|" +
        "Urban Design|City Planning|Spatial Design|Design Lab|Digital Systems|Software Works|Software Group|Dev Labs|" +
        "Brand Design|Visual Arts|Design Studio|Creative Agency|Color Lab|Legal Partners|Law Offices|Law Group|" +
        "Legal Counsel|Legal Group|Law Partners|Law Firm|Radio Network|Media Group|Design Engineers|Civil Engineers|" +
        "Industrial Design|Engineering Group|Applied Design|Design Works|Cargo Lines|Game Works|Game Design|" +
        "Game Studios|Arcade Labs|Game Lab|Data Services|Data Systems|Data Science|Data Lab|Life Insurance|" +
        "Insurance Group|Risk Advisors|Book House|Publishing House|Digital Press|Community Bank|Business Bank|" +
        "Commercial Bank|Savings Bank|Bank & Trust|Digital Bank|Motion Systems|Robot Works|Control Systems|Robot Lab|" +
        "Power Systems|Energy Group|Clean Energy|Space Systems|Flight Systems|Digital Group|Creative Group|Brand Lab|" +
        "Financial Group|Wealth Advisors|Asset Management|Transit Group|Coach Lines|Rail Systems|Trade Partners|" +
        "Continental Group|Regional Services|Trading Group|Global Partners|Global Holdings|Global Group|World Trade")
        .Split('|');

    private static readonly string[] ClassicBrands =
    [
        "Bell & Nair", "Park & Silva", "Ortega", "Bennett", "Lin & Ward", "Wong & Hayes", "Ito & Reed",
        "Kim & Roy", "Shah & Fox", "Cruz", "Hale", "Barlow", "Lakewood", "Westgate", "Graybridge",
        "Silver Hill", "Hillcrest", "Southbank", "Elm Court", "Red Oak", "Portland Row", "Oakley", "Bentham"
    ];
    private static readonly string[] ModernBrands =
    [
        "Frostline", "Tidal Loop", "Cobalt Pine", "Mintwave", "Solstice", "Maple Grid", "Brightmark",
        "Wildleaf", "Coral Peak", "Copper Kite", "Paper Moon", "Neon Fern", "Kitefield", "Pinewell",
        "Ivory Sky", "Trellis", "Moonbeam", "Skylark", "Daylight", "Northstar", "Sundial", "Seaglass"
    ];

    private sealed record Industry(string[] Classic, string[] Modern, Dictionary<string, string> Local, string[] Endings);
    private static readonly Dictionary<string, Industry> Industries = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string[]> Places = new(StringComparer.Ordinal);

    static CompanyNames()
    {
        using var stream = typeof(CompanyNames).Assembly.GetManifestResourceStream("VerticalDistrict.Offices.Companies.json")
            ?? throw new ContentValidationException("Missing office company names.");
        var rows = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(stream)
            ?? throw new ContentValidationException("Invalid office company names.");
        foreach (var d in OfficeCatalog.Rooms)
        {
            if (!rows.TryGetValue(d.PackId, out var row) || !row.TryGetValue("global", out var global)
                || global.Length != 12 || row.Count != 14 || row.Any(p => p.Key != "global" && p.Value.Length != 1))
                throw new ContentValidationException($"Incomplete name vocabulary for {d.Id}.");
            // Source order is six Classic and six Modern examples followed by one Local per site.
            var local = row.Where(p => p.Key != "global").ToDictionary(p => p.Key, p => p.Value[0]);
            var endings = global.Concat(local.Values).Select(Ending).Distinct().ToArray();
            Industries.Add(d.PackId, new(global[..6], global[6..], local, endings));
        }
        foreach (string site in Industries["open_plan"].Local.Keys)
            Places.Add(site, Industries.Values.Select(i => Stem(i.Local[site])).Distinct().ToArray());
    }

    private static string Ending(string name) =>
        CompoundEndings.FirstOrDefault(e => name.EndsWith(" " + e, StringComparison.Ordinal)) ?? name[(name.LastIndexOf(' ') + 1)..];
    private static string Stem(string name) => name[..^(Ending(name).Length + 1)];
    private static string Profile(string id) =>
        OfficeCatalog.ResolvePackId(id) is { } canonical ? OfficeCatalog.Find(canonical)!.PackId : "open_plan";
    private static string Site(string id) => id.Trim().Replace(' ', '-').ToLowerInvariant();
    public static string FirstLocal(string officeId, string siteId) =>
        Industries[Profile(officeId)].Local.GetValueOrDefault(Site(siteId), "");

    // Stable seed material, independent from culture, process string hashes and all tower clocks.
    private static Random Stream(long seed, string profile, string site, string style, int salt)
    {
        uint hash = 2166136261;
        foreach (char c in FormattableString.Invariant($"{seed}|{profile}|{site}|{style}|{salt}"))
            hash = unchecked((hash ^ c) * 16777619);
        return new Random(unchecked((int)hash));
    }

    // Offer the actual examples alongside new combinations. Each pass rotates
    // the endings once, visiting every pair at most once without collision retries.
    private static IEnumerable<string> Options(Random rng, string[] examples, string[] brands, string[] endings)
    {
        var originals = examples.ToArray();
        // Keep the industry examples' own brands for later combinations.
        // A fresh page should not immediately repeat one with a new ending.
        var featured = examples.Select(Stem).Distinct().ToArray();
        var other = brands.Except(featured).ToArray();
        var preferred = examples.Select(Ending).Distinct().ToArray();
        var extras = endings.Except(preferred).ToArray();
        rng.Shuffle(originals);
        rng.Shuffle(featured);
        rng.Shuffle(other);
        rng.Shuffle(preferred);
        rng.Shuffle(extras);
        string[] stems = [.. other, .. featured];
        string[] tails = [.. preferred, .. extras];
        for (int round = 0; round < tails.Length; round++)
            for (int i = 0; i < stems.Length; i++)
            {
                if (round == 0 && i < originals.Length) yield return originals[i];
                yield return $"{stems[i]} {tails[(i + round) % tails.Length]}";
            }
    }

    public static string[] Suggest(string officeId, string siteId, string style, int salt, int count,
        long seed, IReadOnlySet<string> reservedKeys)
    {
        string profile = Profile(officeId);
        var d = Industries[profile];
        string site = Site(siteId);
        string mode = style.Trim().ToLowerInvariant();
        if (!Places.ContainsKey(site)) site = "";
        if (mode == "local" && site == "") return [];
        count = Math.Clamp(count, 1, 100);
        var rng = Stream(seed, profile, site, mode, salt);
        var page = new List<string>(count);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        void Offer(string name)
        {
            if (ValidationError(name).Length != 0) return;
            string key = Key(name);
            if (!reservedKeys.Contains(key) && keys.Add(key)) page.Add(name);
        }

        using var classic = Options(rng, d.Classic, ClassicBrands, d.Endings).GetEnumerator();
        using var modern = Options(rng, d.Modern, ModernBrands, d.Endings).GetEnumerator();
        using var local = Options(rng, [], Places.GetValueOrDefault(site, []), d.Endings).GetEnumerator();
        // Auto starts from a random style and mixes in the local pool once every four offers.
        IEnumerator<string>[] cycle = mode switch
        {
            "classic" => [classic],
            "modern" => [modern],
            "local" => [local],
            _ when site == "" => [classic, modern],
            _ => [classic, modern, classic, local, modern, classic, modern, local]
        };
        int start = rng.Next(cycle.Length);
        bool more;
        do
        {
            more = false;
            for (int i = 0; i < cycle.Length && page.Count < count; i++)
            {
                var candidates = cycle[(start + i) % cycle.Length];
                if (!candidates.MoveNext()) continue;
                more = true;
                Offer(candidates.Current);
            }
        } while (more && page.Count < count);

        // Only a saturated vocabulary reaches this point. Distinct suffixes
        // give a finite upper bound even when every earlier number is reserved.
        if (page.Count < count)
        {
            string root = mode switch
            {
                "local" => d.Local[site],
                "modern" => d.Modern[0],
                _ => d.Classic[0]
            };
            for (long n = 2; page.Count < count && n <= (long)reservedKeys.Count + 2 * count + 2; n++)
                Offer(FormattableString.Invariant($"{root} {n}"));
        }
        return page.ToArray();
    }
}
