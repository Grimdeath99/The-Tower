using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Persistence.Tests;

internal static class CatalogueMigration
{
    // Frozen towers acquire the additive facility definition when saved again. Check both versions
    // explicitly so comparisons of the rest of the world still cover every field and ledger entry.
    internal static void ExpectExpandedCatalogue(JsonObject expected, ContentCatalog catalog)
    {
        var world = expected["world"]!.AsObject();
        if ((string?)world["contentFingerprint"] != ContentFingerprint.ForCatalog(catalog, beforePublicRestroom: true))
            throw new InvalidOperationException("Historical fixture no longer matches the original facility catalogue.");
        world["contentFingerprint"] = ContentFingerprint.ForCatalog(catalog);
        // The extra land is metadata only. In particular, do not edit the fixture's
        // paid floor entries or transport geometry in the expected snapshot.
        world["siteWidth"] = ConstructionWorld.Width;
    }
}
