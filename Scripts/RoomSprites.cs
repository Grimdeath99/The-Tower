using Godot;
using VerticalDistrict.Core;
using System.Text.Json;

namespace VerticalDistrict.Game;

/// <summary>Shared, unscaled regions of the editable sheets under Assets/Rooms.</summary>
internal static partial class RoomSprites
{
    private const string Root = "res://Assets/Rooms/";
    private sealed record SpriteSet(string[] Sheets, Dictionary<string, int[]> Frames);
    private static readonly Dictionary<string, SpriteSet> Index =
        JsonSerializer.Deserialize<Dictionary<string, SpriteSet>>(Godot.FileAccess.GetFileAsString(Root + "frames.json"),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
        ?? throw new InvalidDataException("Room sprite index is missing.");
    private static readonly Dictionary<string, Texture2D> Sheets = new();
    private static readonly Dictionary<(string Id, string Variant), Texture2D> Frames = new();

    static RoomSprites()
    {
        foreach (var d in UtilityCatalog.All)
        {
            var set = Index[d.Id];
            int page = set.Sheets.Length;
            for (int i = 0; i < 12; i++)
                set.Frames["utility-" + i] = [page, 0, i * 56, d.Width * 27 - 3, 56];
            Index[d.Id] = set with { Sheets = [.. set.Sheets, d.Sprite] };
        }
    }

    internal static bool Has(string id, string variant) =>
        Index.TryGetValue(id, out var set) && set.Frames.ContainsKey(variant);

    private static Texture2D LoadSheet(string name)
    {
        if (Sheets.TryGetValue(name, out var texture)) return texture;
        return Sheets[name] = ReadSheet(name);
    }

    private static Texture2D ReadSheet(string name, bool owned = false)
    {
        // A temporary validator or an evictable motion page must never
        // dispose the shared Godot resource used by another draw list.
        var cache = owned ? ResourceLoader.CacheMode.Ignore : ResourceLoader.CacheMode.Reuse;
        if (name.StartsWith("res://vd_utilities/")) return ResourceLoader.Load<Texture2D>(name, "", cache)
            ?? throw new InvalidDataException($"Missing utility sheet {name}.");
        // A Windows player can replace an individual PNG beside the executable.
        // Project runs use the editor's lossless import, as do unmodified exports.
        if (!OS.HasFeature("editor"))
        {
            string path = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "Assets", "Rooms", name);
            if (File.Exists(path))
            {
                using var replacement = new Image();
                if (replacement.LoadPngFromBuffer(File.ReadAllBytes(path)) == Error.Ok)
                {
                    var original = GD.Load<Texture2D>(Root + name);
                    if (original != null && original.GetSize() == replacement.GetSize())
                        return ImageTexture.CreateFromImage(replacement);
                }
                GD.PushWarning($"Room sheet {name} has invalid PNG data or dimensions. Using the packaged version.");
            }
        }
        return ResourceLoader.Load<Texture2D>(Root + name, "", cache)
            ?? throw new InvalidDataException($"Missing room sheet {name}.");
    }

    internal static Texture2D Get(string id, string variant)
    {
        var key = (id, variant);
        if (Frames.TryGetValue(key, out var cached)) return cached;
        if (!Index.TryGetValue(id, out var set) || !set.Frames.TryGetValue(variant, out var rect))
            throw new InvalidDataException($"Missing room sprite {id}/{variant}.");
        return Frames[key] = new AtlasTexture
        {
            Atlas = LoadSheet(set.Sheets[rect[0]]),
            Region = new Rect2(rect[1], rect[2], rect[3], rect[4]),
            FilterClip = true
        };
    }

    // Only the three facilities with independent station overlays need CPU pixels.
    // Keep one source image per sheet and return a private copy of the exact frame.
    private static readonly Dictionary<Texture2D, Image> Layers = new();
    internal static Image GetImage(string id, string variant)
    {
        var frame = (AtlasTexture)Get(id, variant);
        if (!Layers.TryGetValue(frame.Atlas, out var sheet))
        {
            sheet = frame.Atlas.GetImage();
            if (sheet.GetFormat() != Image.Format.Rgba8) sheet.Convert(Image.Format.Rgba8);
            Layers.Add(frame.Atlas, sheet);
        }
        return sheet.GetRegion((Rect2I)frame.Region);
    }

    internal static string ValidateCatalog(ContentCatalog catalog)
    {
        foreach (var room in catalog.Definitions)
            if (!Index.TryGetValue(room.Id, out var roomSet) || roomSet.Frames.Count == 0)
                throw new InvalidDataException($"Missing room sprites for {room.Id}.");
        int sheets = 0, frames = 0;
        foreach (var (id, set) in Index)
        {
            // Validate one page at a time without pinning every animation in the play cache.
            var sizes = set.Sheets.Select(path =>
            {
                if (Sheets.TryGetValue(path, out var loaded)) return loaded.GetSize();
                using var page = ReadSheet(path, owned: true);
                return page.GetSize();
            }).ToArray();
            sheets += sizes.Length;
            foreach (var (variant, rect) in set.Frames)
            {
                if (rect.Length != 5 || rect[0] < 0 || rect[0] >= sizes.Length ||
                    rect[1] < 0 || rect[2] < 0 || rect[3] < 1 || rect[4] < 1 ||
                    rect[1] + rect[3] > sizes[rect[0]].X || rect[2] + rect[4] > sizes[rect[0]].Y)
                    throw new InvalidDataException($"Invalid room sprite bounds for {id}/{variant}.");
                frames++;
            }
        }
        return $"{catalog.Definitions.Count} room types, {sheets} sheets and {frames} named frames.";
    }
}
