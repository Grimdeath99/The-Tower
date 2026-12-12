using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Persistence;

/// <summary>Floors indexes occupied structural levels. The purchase and demolition ledger replays
/// their exact coverage. Schema 4 adds lobby volumes and extensions, schema 3 adds partial slabs,
/// and schema 1 and 2 purchases cover the original 32 bays. A lobby void is never a structural level.
/// Draft gestures, route caches and visual edges are never serialized here.</summary>
public sealed record ConstructionSnapshot(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] string ContentFingerprint,
    [property: JsonRequired] long StartingCashMinor,
    [property: JsonRequired] long CashMinor,
    [property: JsonRequired] int Rank,
    [property: JsonRequired] long NextRoomId,
    [property: JsonRequired] long CommandSequence,
    [property: JsonRequired] int TopologyVersion,
    [property: JsonRequired] int[] Floors,
    [property: JsonRequired] RoomInstance[] Rooms,
    [property: JsonRequired] LedgerEntry[] Ledger,
    [property: JsonRequired] ConstructionClockSnapshot? Clock = null)
{
    // Unversioned here so earlier snapshots can inherit today's site without
    // rewriting the original save or any historical ledger entry.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? SiteWidth { get; init; }
}

/// <summary>Keep decimal JSON integers exact across the old 32-bit and wider ledgers.</summary>
internal sealed class BayMaskConverter : JsonConverter<BigInteger?>
{
    public override BigInteger? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number ||
            (reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length) > ConstructionWorld.MaximumSiteWidth / 3 + 1)
            throw new JsonException("Invalid construction coverage.");
        if (reader.TryGetUInt64(out var small)) return small;
        using var token = JsonDocument.ParseValue(ref reader);
        if (!BigInteger.TryParse(token.RootElement.GetRawText(), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value.GetBitLength() > ConstructionWorld.MaximumSiteWidth)
            throw new JsonException("Construction coverage exceeds the permitted range.");
        return value;
    }

    public override void Write(Utf8JsonWriter writer, BigInteger? value, JsonSerializerOptions options)
    {
        if (value is { } mask) writer.WriteRawValue(mask.ToString(CultureInfo.InvariantCulture));
        else writer.WriteNullValue();
    }
}

public sealed record ConstructionClockSnapshot(
    [property: JsonRequired] long CurrentTick,
    [property: JsonRequired] long FirstSimulationSequence);

public sealed class SaveValidationException(string message) : ArgumentException(message);

public static class ContentFingerprint
{
    /// <summary>Retain the original facility fingerprint for schemas predating variable lobbies.</summary>
    public static string ForCatalog(ContentCatalog catalog, bool beforePublicRestroom = false)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            catalog.SchemaVersion,
            catalog.CurrencyCode,
            catalog.MinorUnitsPerMajor,
            catalog.FloorConstructionCostMinor,
            Ranks = catalog.Ranks.OrderBy(rank => rank.Rank),
            Facilities = catalog.Definitions.Where(d => !beforePublicRestroom || d.Id != "public-restroom")
                .OrderBy(definition => definition.Id, StringComparer.Ordinal)
        });
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static string ForLobbyCatalog(ContentCatalog catalog)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            FacilitiesHash = ForCatalog(catalog),
            Variants = catalog.LobbyVariants.OrderBy(v => v.Id, StringComparer.Ordinal)
        });
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}

public static class ConstructionSaveCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    public static string Serialize(ConstructionWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return JsonSerializer.Serialize(world.CaptureSnapshot(), Options);
    }

    public static ConstructionWorld Deserialize(ContentCatalog catalog, string json, int siteWidth = ConstructionWorld.Width)
    {
        try
        {
            StrictJson.Validate(json);
            if (JsonNode.Parse(json) is JsonObject root && UpgradeLegacySnapshot(root)) json = root.ToJsonString();
            var snapshot = JsonSerializer.Deserialize<ConstructionSnapshot>(json, Options)
                ?? throw new SaveValidationException("The save is empty.");
            return ConstructionWorld.FromSnapshot(catalog, snapshot, siteWidth);
        }
        catch (JsonException error)
        {
            throw new SaveValidationException($"Invalid save JSON: {error.Message}");
        }
    }

    /// <summary>Version 1 stored structural command ordinals. Preserve them exactly and record no adopted clock.</summary>
    internal static bool UpgradeLegacySnapshot(JsonObject snapshot)
    {
        if (snapshot["schemaVersion"] is not JsonValue value || !value.TryGetValue<int>(out var version) || version != 1)
            return false;
        if (snapshot.ContainsKey("clock")) throw new SaveValidationException("Construction schema 1 cannot contain clock metadata.");
        snapshot["schemaVersion"] = 2;
        snapshot["clock"] = null;
        return true;
    }
}

internal static class StrictJson
{
    internal static void Validate(string json)
    {
        using var document = JsonDocument.Parse(json);
        RequireUniqueNames(document.RootElement);
    }

    private static void RequireUniqueNames(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new JsonException($"Duplicate property '{property.Name}'.");
                RequireUniqueNames(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray()) RequireUniqueNames(child);
        }
    }
}
