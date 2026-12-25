using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal static partial class RoomSprites
{
    internal const int Phases = 6;
    private static readonly (RoomVisualState State, string Prefix, int Fps)[] MotionRows =
    [
        (RoomVisualState.SomePeople, "some", 4),
        (RoomVisualState.Busy, "busy", 6),
        (RoomVisualState.Closed, "closed", 2),
        (RoomVisualState.Construction, "construction", 6),
        (RoomVisualState.Vacant, "vacant", 3)
    ];

    private static int Row(RoomVisualState state) => state switch
    {
        RoomVisualState.SomePeople => 0, RoomVisualState.Busy => 1,
        RoomVisualState.Closed => 2, RoomVisualState.Construction => 3,
        RoomVisualState.Vacant => 4, _ => -1
    };

    internal static int Phase(RoomVisualState state, long roomId, double seconds, bool motion)
    {
        int row = Row(state);
        if (!motion || row < 0) return 0;
        // A physical room keeps the same phase in the tower and its inspector.
        return (int)(((long)(seconds * MotionRows[row].Fps) + roomId % Phases) % Phases);
    }

    // Large buildings can contain hundreds of different designs. Keep the
    // animation textures out of the permanent catalogue thumbnail cache.
    private sealed class MotionPage(Texture2D texture, ulong frame, int width, int height)
    {
        internal readonly Texture2D Texture = texture;
        internal readonly int Width = width;
        internal readonly int Height = height;
        internal readonly long Bytes = 4L * texture.GetWidth() * texture.GetHeight();
        internal ulong LastDraw = frame;
    }

    private static readonly Dictionary<string, MotionPage> Pages = new();
    private const long CacheBudget = 96L * 1024 * 1024;
    private static long _motionBytes;

    internal static void TrimMotionCache()
    {
        if (_motionBytes <= CacheBudget) return;
        var now = Engine.GetProcessFrames();
        foreach (var (id, page) in Pages)
        {
            // Keep every texture referenced by a current or recent draw list.
            if (page.LastDraw + 2 >= now) continue;
            Pages.Remove(id);
            _motionBytes -= page.Bytes;
            page.Texture.Dispose();
        }
    }

    internal static void DrawMotion(CanvasItem surface, Rect2 target, string id, RoomVisualState state, int phase)
    {
        int row = Row(state);
        if (row < 0) return;
        var frame = Engine.GetProcessFrames();
        if (!Pages.TryGetValue(id, out var page))
        {
            var set = Index[id];
            var cell = set.Frames["motion-some-0"];
            page = new MotionPage(ReadSheet(set.Sheets[cell[0]], owned: true), frame, cell[3], cell[4]);
            Pages.Add(id, page);
            _motionBytes += page.Bytes;
        }
        page.LastDraw = frame;
        var source = new Rect2(phase * page.Width, row * page.Height, page.Width, page.Height);
        // Compact stores, cinema and subway rooms in historical saves keep
        // their exact old bounds. Lobby extensions repeat on a native grid.
        if (id != "lobby")
        {
            surface.DrawTextureRectRegion(page.Texture, target, source);
            return;
        }
        float bottom = target.End.Y;
        for (int x = 0; x < target.Size.X; x += page.Width + 3)
        {
            var size = new Vector2(Math.Min(page.Width, target.Size.X - x), Math.Min(page.Height, target.Size.Y));
            surface.DrawTextureRectRegion(page.Texture, new Rect2(target.Position.X + x, bottom - size.Y, size.X, size.Y),
                new Rect2(source.Position, size));
        }
    }

    internal static string ValidateMotion(ContentCatalog catalog)
    {
        int vacant = 0, loops = 0;
        var pages = new HashSet<string>();
        foreach (var room in catalog.Definitions)
        {
            var set = Index[room.Id];
            int w = 27 * room.Width - 3, h = 64 * room.Height - 8;
            bool supportsVacancy = RoomVisualProfile.For(room.Id).Vacancy != RoomVacancyPolicy.None;
            if (supportsVacancy) vacant++;
            string file = $"Motion/{room.Id}.png";
            if (!pages.Add(file)) throw new InvalidDataException($"Repeated motion sheet {file}.");
            int sheet = Array.IndexOf(set.Sheets, file);
            if (sheet < 0) throw new InvalidDataException($"Missing motion sheet {file}.");
            foreach (var (state, prefix, fps) in MotionRows)
            {
                bool applies = state != RoomVisualState.Vacant || supportsVacancy;
                if (applies) loops++;
                for (int t = 0; t < Phases; t++)
                {
                    string key = $"motion-{prefix}-{t}";
                    if (set.Frames.TryGetValue(key, out var cell) != applies ||
                        applies && !cell!.SequenceEqual([sheet, t * w, Row(state) * h, w, h]))
                        throw new InvalidDataException($"Invalid {room.Id} animation frame {key}.");
                    if (Phase(state, 12, (t + .25) / fps, true) != t || Phase(state, 13, t, false) != 0)
                        throw new InvalidDataException($"Incorrect playback timing for {state}.");
                }
            }
        }
        return $"{pages.Count} designs, {vacant} vacancy rows, {loops} loops, {loops * Phases} frames.";
    }
}
