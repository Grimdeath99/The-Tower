using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Two eight-bay panels side by side (day, night). Rows 0, 1–2 and 3–5
    // are the three hall heights. The deck and its front rail have separate
    // layers so real travellers remain visible through the glass.
    private const int SkyPanel = 8 * Bay;
    private const int SkyDeck = 6, SkyRail = 7, SkyWorks = 8, SkyGate = 9, SkyDeckPreview = 10;
    private static Texture2D? _skySheet;
    private static Texture2D SkySheet => _skySheet ??= GD.Load<Texture2D>("res://Assets/Cutaway/sky-transfers.png");
    private static readonly Texture2D?[] SkyCards = new Texture2D?[4];
    private readonly List<(SkyStructure Structure, string Status)> _visibleSky = [];

    private static int SkyHallRow(int height) => height * (height - 1) / 2;

    internal static Texture2D SkyThumbnail(bool bridge, int height = 1)
    {
        height = bridge ? 1 : Math.Clamp(height, 1, 3);
        int row = bridge ? SkyDeckPreview : SkyHallRow(height);
        return SkyCards[bridge ? 0 : height] ??= new AtlasTexture
        {
            Atlas = SkySheet, Region = new Rect2(0, row * Story, SkyPanel, height * Story), FilterClip = true
        };
    }

    // Both end caps stay at the walls. Never slice the double-width sign or
    // chandelier. Repeat window, planter and bench modules as the room grows.
    private static int SkyModule(int bay, int width)
    {
        if (bay == 0) return 0;
        if (bay == width - 1) return 7;
        if (width == 3) return 1;
        int center = (width - 2) / 2;
        if (bay < center) return 1 + (bay - 1) % 2;
        if (bay > center + 1) return 6 - (width - 2 - bay) % 2;
        return 3 + bay - center;
    }

    private void DrawSkyBand(int x, int floor, int width, int height, int row, Color tint, bool secondPanel)
    {
        int y = -(floor + height) * Story;
        int panel = secondPanel ? SkyPanel : 0;
        int first = Math.Max(x, _visibleFirst), end = Math.Min(x + width, _visibleEnd);
        for (int bay = first; bay < end; bay++)
        {
            if (width == 1 && row != SkyGate && row != SkyWorks)
            {
                // A short gap still has an end cap on both adjoining facades.
                const int half = Bay / 2;
                DrawTextureRectRegion(SkySheet, new Rect2(bay * Bay, y, half, height * Story),
                    new Rect2(panel, row * Story, half, height * Story), tint);
                DrawTextureRectRegion(SkySheet, new Rect2(bay * Bay + half, y, Bay - half, height * Story),
                    new Rect2(panel + SkyPanel - Bay + half, row * Story, Bay - half, height * Story), tint);
                continue;
            }
            int source = panel + SkyModule(bay - x, width) * Bay;
            DrawTextureRectRegion(SkySheet, new Rect2(bay * Bay, y, Bay, height * Story),
                new Rect2(source, row * Story, Bay, height * Story), tint);
        }
    }

    private void DrawSkyPreview(bool bridge, int x, int floor, int width, int height, Color tint)
    {
        height = bridge ? 1 : Math.Clamp(height, 1, 3);
        DrawSkyBand(x, floor, width, height, bridge ? SkyDeckPreview : SkyHallRow(height),
            tint, CurrentSky.Atmosphere.X < .36f);
    }

    private void DrawSkyStructures()
    {
        _visibleSky.Clear();
        foreach (var s in OwnerGame.World.SkyStructures)
        {
            if (!VisibleSpan(s.X * Bay, s.End * Bay) || -s.Floor * Story * Zoom + Origin.Y < 0 ||
                -(s.Floor + s.Height) * Story * Zoom + Origin.Y > Size.Y) continue;
            string status = OwnerGame.Session.SkyStatus(s.Id);
            _visibleSky.Add((s, status));
            Color light = status switch
            {
                "Open" => Colors.White,
                "Building" => C("8ca1b5"),
                _ => C("697793")
            };
            DrawSkyBand(s.X, s.Floor, s.Width, s.Height, s.IsBridge ? SkyDeck : SkyHallRow(s.Height),
                light, CurrentSky.Atmosphere.X < .36f);
            // A transport shaft or flight installed in a hall remains in front of
            // its gates and scaffolding. Bridge rails go in front of pedestrians.
            if (!s.IsBridge) DrawSkyAccess(s, status);
        }
    }

    private void DrawSkyAccess(SkyStructure s, string status)
    {
        if (status == "Building")
        {
            for (int level = 0; level < s.Height; level++)
                DrawSkyBand(s.X, s.Floor + level, s.Width, 1, SkyWorks, Colors.White, RoomPhase(s.Id + level, 2, 2) == 1);
        }
        else if (status is "Closed" or "No path" or "Draining")
        {
            DrawSkyBand(s.X, s.Floor, 1, 1, SkyGate, Colors.White, false);
            if (s.Width > 1) DrawSkyBand(s.End - 1, s.Floor, 1, 1, SkyGate, Colors.White, false);
        }
    }

    private void DrawSkyFronts()
    {
        foreach (var (s, status) in _visibleSky)
        {
            if (s.IsBridge)
            {
                DrawSkyBand(s.X, s.Floor, s.Width, 1, SkyRail, Colors.White, false);
                DrawSkyAccess(s, status);
            }

            var bounds = new Rect2(s.X * Bay, -(s.Floor + s.Height) * Story, s.Width * Bay, s.Height * Story);
            string label = status == "Open" ? "" : status;
            Color accent = status is "Building" or "Draining" ? C("ffd275") : C("ff968d");
            if (OwnerGame.Overlay == "Traffic" && status == "Open")
            {
                int count = OwnerGame.Session.SkyPeople(s.Id);
                accent = count >= s.Width * 2 ? C("ff9980") : count > 0 ? C("68f6bc") : C("8ed8ff");
                label = count.ToString();
                DrawRect(new Rect2(bounds.Position.X, bounds.End.Y - 4, bounds.Size.X, 3), accent);
            }
            if (label.Length != 0)
            {
                int size = Zoom < .65f ? 16 : 12;
                float textWidth = OwnerGame.Theme.DefaultFont.GetStringSize(label, fontSize: size).X + 10;
                float origin = bounds.GetCenter().X;
                if (!s.IsBridge && _passages.Count > 0)
                {
                    var clear = RoomSpans(s.X, s.Floor + s.Height - 1, s.Width)
                        .DefaultIfEmpty().MaxBy(span => span.End - span.Start);
                    if ((clear.End - clear.Start) * Bay >= textWidth) origin = (clear.Start + clear.End) * Bay * .5f;
                }
                float center = Mathf.Clamp(origin, _visibleFirst * Bay + textWidth * .5f,
                    _visibleEnd * Bay - textWidth * .5f);
                var at = new Vector2(Mathf.Round(center - textWidth * .5f), bounds.Position.Y + 1);
                var box = new Rect2(at, new Vector2(textWidth, size + 6));
                DrawRect(box, C("0b1c2b"));
                DrawRect(box, accent, false, 1);
                Caption(at + new Vector2(5, size + 1), label, size, accent);
            }
            if (OwnerGame.SelectedSkyId == s.Id) DrawRect(bounds, C("ffce79"), false, 2 / Zoom);
        }
    }
}
