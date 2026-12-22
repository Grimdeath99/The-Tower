using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core.Persistence;

public enum SaveKind { Manual, Quick, Auto }

public sealed record SaveEntry(string Id, string Name, SaveKind Kind, string TowerId, string Tower,
    string Location, string Clock, DateTime SavedUtc, bool HasBackup, string? Error = null)
{
    public bool Usable => Error == null;
    public TowerPreview? Preview { get; init; }
    // The browser selects a particular generation. Replacing the file externally, even
    // with an equally valid save under the same name, invalidates the selection.
    internal string? Revision { get; init; }
    internal string? BackupRevision { get; init; }
    internal bool HasPrimary { get; init; } = true;
}

public sealed record SaveListing(IReadOnlyList<SaveEntry> Entries, SaveEntry? Continue, string? Warning);
public sealed record LoadedSave(GameSession Game, string TowerId, int Speed, string Name, bool Recovered = false);

/// <summary>Versioned, checksummed UTF-8 envelope around the game's own versioned session.</summary>
internal sealed class PortableSave(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    private const int Version = 1;
    private const string Content = "vertical-district";
    private static readonly JsonSerializerOptions Compact = new(SimulationRules.JsonOptions) { WriteIndented = false };
    private static readonly JsonSerializerOptions Envelope = new(Compact) { MaxDepth = 66 };
    private static readonly UTF8Encoding Utf8 = new(false, true);

    private sealed record Header(int Version, string Content, string Build, int Schema, string Id, string Name,
        [property: JsonRequired] SaveKind Kind, string TowerId, string Tower, string Location, string Clock,
        DateTime SavedUtc, [property: JsonRequired] int Speed);

    internal static bool ValidId(string? id) => Guid.TryParseExact(id, "N", out var guid)
        && guid != Guid.Empty && guid.ToString("N") == id;

    internal static bool ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 1024 ||
            name.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029')) return false;
        try { Utf8.GetByteCount(name); }
        catch (EncoderFallbackException) { return false; }
        return new StringInfo(name).LengthInTextElements <= 64 &&
            name.EnumerateRunes().Any(r => !Rune.IsWhiteSpace(r) && Rune.GetUnicodeCategory(r)
                is not (UnicodeCategory.Format or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark));
    }

    private static void CheckHeader(Header h)
    {
        if (h.Version != Version) throw new SaveValidationException("Unsupported .vdsave file version.");
        if (h.Content != Content) throw new SaveValidationException("This save requires different game content.");
        if (!ValidName(h.Name)) throw new SaveValidationException("Use 1–64 visible characters on one line for the save name.");
        if (!ValidId(h.Id) || !ValidId(h.TowerId) || !Enum.IsDefined(h.Kind) ||
            h.SavedUtc.Kind != DateTimeKind.Utc || h.Speed is not (0 or 1 or 2 or 4) ||
            new[] { h.Tower, h.Location, h.Clock, h.Build }.Any(s => string.IsNullOrWhiteSpace(s) ||
                s.Length > 128 || s.Any(char.IsControl)))
            throw new SaveValidationException("The save header is damaged or incomplete.");
    }

    private static string Tower(GameSession game) => game.TowerName ?? "Untitled tower";

    private static SaveEntry Describe(Header h, byte[] bytes, GameSession game) =>
        new(h.Id, h.Name, h.Kind, h.TowerId, h.Tower, h.Location, h.Clock, h.SavedUtc, false)
        { Revision = Hash(bytes), Preview = TowerPreview.Capture(game) };

    internal static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    // All reconstruction and legacy migrations happen in detached candidates. The game
    // session validator also checks the actual content, rules and geography fingerprints.
    internal GameSession ReadLegacy(byte[] bytes)
    {
        ReadOnlySpan<byte> data = bytes;
        if (data.StartsWith(Encoding.UTF8.Preamble)) data = data[Encoding.UTF8.Preamble.Length..];
        return GameSession.Deserialize(catalog, rules, locations, Utf8.GetString(data));
    }

    private GameSession ReadWorld(JsonElement world, int schema)
    {
        if (schema <= 0 || !world.TryGetProperty("schemaVersion", out var version) ||
            version.GetInt32() != schema || !world.TryGetProperty("world", out _))
            throw new SaveValidationException("Missing session data or incompatible world schema version.");
        return GameSession.FromSaveElement(catalog, rules, locations, world);
    }

    internal (SaveEntry Entry, byte[] Bytes) Encode(SessionSnapshot snapshot, string id, string name, SaveKind kind,
        string towerId, int speed, DateTime savedUtc)
    {
        var world = JsonSerializer.SerializeToElement(snapshot, Compact);
        var game = ReadWorld(world, snapshot.SchemaVersion);
        var header = new Header(Version, Content, typeof(GameSession).Assembly.GetName().Version!.ToString(),
            snapshot.SchemaVersion, id, name, kind, towerId, Tower(game), locations.Get(game.LocationId).Name,
            game.ClockText, savedUtc, speed);
        var bytes = Pack(header, world);
        return (Describe(header, bytes, game), bytes);
    }

    // Keep the exact session, original build, speed and time from the verified file.
    // A rename must not apply migrations or capture the tower currently being played.
    internal static byte[] Rename(byte[] verified, string name)
    {
        using var document = JsonDocument.Parse(verified, new JsonDocumentOptions { MaxDepth = 66 });
        var payload = document.RootElement.GetProperty("payload");
        var header = payload.GetProperty("header").Deserialize<Header>(Compact)!;
        return Pack(header with { Name = name }, payload.GetProperty("world"));
    }

    private static byte[] Pack(Header header, JsonElement world)
    {
        CheckHeader(header);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { header, world }, Envelope);
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("sha256", Hash(payload));
            writer.WritePropertyName("payload");
            writer.WriteRawValue(payload, skipInputValidation: true);
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }

    // Hash the original UTF-8 slice. Re-encoding GetRawText would allocate both
    // a string and another byte array as large as the entire saved world.
    private static string PayloadHash(ReadOnlySpan<byte> bytes)
    {
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { MaxDepth = 66 });
        reader.Read(); // Already validated as an object by Decode.
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            bool payload = reader.ValueTextEquals("payload"u8);
            reader.Read();
            int start = (int)reader.TokenStartIndex;
            reader.Skip();
            if (payload) return Hash(bytes[start..(int)reader.BytesConsumed]);
        }
        throw new JsonException("Missing save payload.");
    }

    internal (SaveEntry Entry, LoadedSave Session) Decode(byte[] bytes, string? expectedId = null)
    {
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 66 });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 2 ||
            !root.TryGetProperty("payload", out var payload) || !root.TryGetProperty("sha256", out var hash) ||
            hash.GetString() != PayloadHash(bytes))
            throw new SaveValidationException("The save is damaged or incomplete. Its checksum does not match.");
        if (payload.EnumerateObject().Count() != 2 || !payload.TryGetProperty("header", out var header) ||
            !payload.TryGetProperty("world", out var world)) throw new JsonException();
        StrictJson.RequireUniqueNames(header);
        var h = header.Deserialize<Header>(Compact) ?? throw new JsonException();
        CheckHeader(h);
        if (expectedId != null && h.Id != expectedId)
            throw new SaveValidationException("The file ID changed. Import a portable copy to create a new slot.");
        var game = ReadWorld(world, h.Schema);
        if (h.Tower != Tower(game) || h.Location != locations.Get(game.LocationId).Name || h.Clock != game.ClockText)
            throw new SaveValidationException("The save details do not match the tower.");
        return (Describe(h, bytes, game), new LoadedSave(game, h.TowerId, h.Speed, h.Name));
    }
}
