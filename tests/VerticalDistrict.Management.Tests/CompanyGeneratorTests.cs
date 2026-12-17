using System.Text;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterCompanyGenerator(Action<string, Action> test)
    {
        test("Company names: every industry, style and city plus Global and original office aliases", CompanyVocabulary);
        test("Company names: deterministic pages, preview purity and exhausted local vocabulary", CompanyNamePages);
        test("Company names: Unicode display, duplicate keys, spaces, controls and 40-character limit", CompanyUnicode);
    }

    private static void CompanyVocabulary()
    {
        using var resource = typeof(CompanyNames).Assembly.GetManifestResourceStream("VerticalDistrict.Offices.Companies.json")!;
        var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(resource)!;
        var examples = data.Values.SelectMany(row => row.Values).SelectMany(pool => pool).ToArray();
        Check(examples.Length == 600 && examples.All(n => CompanyNames.ValidationError(n) == "") &&
            examples.Select(CompanyNames.Key).Distinct().Count() == examples.Length, "Invalid or repeated CSV names.");
        var taken = new HashSet<string>();
        foreach (var office in OfficeCatalog.Rooms)
        {
            var row = data[office.PackId];
            foreach (var location in Locations.Locations)
            {
                string city = location.Id;
                var local = row[city].Single();
                Check(CompanyNames.FirstLocal(office.Id, city) == local, "Incorrect city example.");
                foreach (string style in new[] { "auto", "local", "classic", "modern" })
                {
                    var names = CompanyNames.Suggest(office.Id, city, style, 13, 6, 2407, taken);
                    Check(names.Length == 6 && names.Select(CompanyNames.Key).Distinct().Count() == 6 &&
                        names.All(name => CompanyNames.ValidationError(name) == ""),
                        $"Invalid suggestions for {city}/{office.Id}/{style}.");
                    if (style is "classic" or "modern")
                        Check(row["global"].Skip(style == "classic" ? 0 : 6).Take(6).Contains(names[0]),
                            "Wrong CSV style at the start of the page.");
                    if (style == "local")
                        Check(names.All(n => data.Values.Any(r => n.StartsWith(r[city][0].Split(' ')[0] + " ",
                            StringComparison.Ordinal))), $"Name outside the {city} place pool.");
                }
            }
        }
        string[] Global(string office) => CompanyNames.Suggest(office, "", "Auto", 79, 6, 2407, taken);
        var original = Global("office");
        Check(original.Length == 6 && original.SequenceEqual(Global("open_plan"))
            && original.SequenceEqual(Global("unknown")) && original.SequenceEqual(Global("office-open-plan")),
            "The original office and fallback must use the Open-Plan vocabulary.");
        Check(CompanyNames.Suggest("office", "", "local", 0, 6, 2407, taken).Length == 0,
            "A Local suggestion was available before choosing a location.");
    }

    private static void CompanyNamePages()
    {
        var taken = new HashSet<string> { CompanyNames.Key("Kiyosumi Counsel") };
        string[] Page(int salt, int count = 6, long seed = 2407, string site = "tokyo") =>
            CompanyNames.Suggest("legal_duplex", site, "Local", salt, count, seed, taken);
        var page = Page(0);
        Check(taken.Count == 1 && page.All(n => !taken.Contains(CompanyNames.Key(n))), "Preview changed or ignored reservations.");
        Check(!page.SequenceEqual(Page(1)) && !page.SequenceEqual(Page(0, seed: 891))
            && !page.Intersect(Page(0, site: "new-york")).Any() && page.SequenceEqual(Page(0)),
            "Suggestions must respond to shuffle, seed and location and still replay.");
        Check(page.SequenceEqual(CompanyNames.Suggest("office-legal-duplex", "Tokyo", "local", 0, 6, 2407, taken)),
            "Pack ID and host ID have different results.");
        Check(Page(int.MinValue, 0).Length == 1 && Page(int.MaxValue, 101).Length == 100,
            "Page bounds were not respected.");
        // Tokyo has twelve supplied place stems. Request enough pages to exhaust
        // all of their legal endings and run through already taken numeric suffixes.
        for (int i = 0; i < 4; i++)
        {
            var names = Page(3, 100);
            Check(names.Length == 100 && names.All(n => CompanyNames.ValidationError(n) == "" &&
                taken.Add(CompanyNames.Key(n))), "Missing names or duplicate during local pool exhaustion.");
            if (i == 0) Check(names.All(n => !n.Any(char.IsDigit)), "Numbered names before exhausting local alternatives.");
            if (i == 3) Check(names.All(n => n.StartsWith("Kiyosumi Counsel ", StringComparison.Ordinal) &&
                char.IsDigit(n[^1])), "Exhaustion lost the city or legal profile.");
        }
    }

    private static void CompanyUnicode()
    {
        var spelling = "  東 京\u3000  Kīhei\u00A0  ４२!  ";
        Check(CompanyNames.Clean(spelling) == "東 京 Kīhei ４२!" && CompanyNames.ValidationError(spelling) == "",
            "Lost the Unicode spelling during whitespace cleanup.");
        Check(CompanyNames.Key("Iron Harbor Legal") == CompanyNames.Key(" IRON-Harbor Legal! ") &&
            CompanyNames.Key("Kīhei") == CompanyNames.Key("KI\u0304HEI"), "Case, punctuation or normalization bypassed a conflict.");
        string forty = string.Concat(Enumerable.Repeat("\U00020000", 40));
        Check(forty.EnumerateRunes().Count() == CompanyNames.Limit && CompanyNames.ValidationError("  " + forty) == "" &&
            CompanyNames.ValidationError(forty + "a") != "", "Length must count Unicode characters after trimming.");
        foreach (var text in new[] { "", " \u3000 ", "# &?!", "\u200BLegal", "Legal\n", "a\tb", "Legal\u202e",
            "x\u0000y", "x\u00ad", "x\uD800", "A\u2028B", "Law\u3164Firm" })
            Check(CompanyNames.ValidationError(text) != "", "Accepted an empty, punctuation-only, invisible or invalid name.");
    }
}
