using Godot;
using Pixels = VerticalDistrict.Game.TowerCanvas.PixelArt;

namespace VerticalDistrict.Game;

/// <summary>Decorative elevation. Only the local animation clock and framing can change.</summary>
public partial class TitleBackdrop : Control
{
    private const int Ground = 856, Story = 64, TowerWidth = 736, Levels = 11;
    private const int Shaft = 332, ShaftWidth = 88;
    private const int Roof = Ground - Levels * Story;
    private Texture2D _atlas = null!, _office = null!, _sky = null!, _shade = null!, _facade = null!;
    private Texture2D _lobby = null!, _car = null!;
    private Texture2D? _upperSky;
    private readonly Texture2D[,] _people = new Texture2D[4, 4];
    private double _time;
    private bool _reducedMotion;
    [Export]
    public bool ReducedMotion
    {
        get => _reducedMotion;
        set
        {
            _reducedMotion = value;
            if (IsInsideTree()) SetProcess(!value);
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
        SetProcess(!ReducedMotion);
        _atlas = GD.Load<Texture2D>("res://Assets/Cutaway/interiors.png");
        _office = GD.Load<Texture2D>("res://Assets/Cutaway/office.png");
        _sky = Paint(1450, 470, PaintSky);
        _shade = Paint(512, 1, PaintShade);
        _facade = Paint(TowerWidth + 32, Ground + 20, PaintFacade);
        _lobby = Paint(12 * 27, 3 * Story - 6, p => TowerCanvas.PaintLobby(p, 12, "grand"));
        _car = Paint(36, 50, PaintCar);
        for (int person = 0; person < 4; person++)
        for (int pose = 0; pose < 4; pose++)
            _people[person, pose] = Paint(16, 29, p => PaintPerson(p, person, pose));
        Resized += QueueRedraw;
    }

    private static ImageTexture Paint(int width, int height, Action<Pixels> draw)
    {
        using var pixels = new Pixels(width, height);
        draw(pixels);
        return pixels.Finish();
    }

    public override void _Process(double delta)
    {
        int frame = (int)(_time * 24);
        _time += delta;
        if ((int)(_time * 24) != frame) QueueRedraw();
    }

    public override void _Draw()
    {
        if (Size.X <= 0 || Size.Y <= 0) return;
        // The entire elevation, its inhabitants and the street share a single pixel grid.
        // Expand the visible city at wider ratios. Tall windows gain more sky.
        float zoom = Math.Min(Size.Y / 940, Size.X / 1550);
        var origin = new Vector2(Size.X * .704f - TowerWidth * zoom / 2, Size.Y - 940 * zoom).Round();
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("091326"));
        DrawSetTransform(origin, 0, Vector2.One * zoom);
        if (origin.Y > 0)
        {
            // Continue up from the top colour of the city texture on taller screens.
            _upperSky ??= Paint(704, 256, PaintUpperSky);
            for (float x = -origin.X / zoom; x < (Size.X - origin.X) / zoom; x += 1408)
                DrawTextureRect(_upperSky, new Rect2(x, -512, 1408, 512), false);
        }
        float start = TowerWidth / 2 - 1840;
        while (origin.X + start * zoom > 0) start -= 2900;
        for (float x = start; x < (Size.X - origin.X) / zoom; x += 2900)
            DrawTextureRect(_sky, new Rect2(x, 0, 2900, 940), false);
        DrawSetTransform(Vector2.Zero, 0);
        DrawTextureRect(_shade, new Rect2(Vector2.Zero, Size), false);
        DrawSetTransform(origin, 0, Vector2.One * zoom);
        DrawTexture(_facade, new Vector2(-16, 0));
        DrawTexture(_lobby, new Vector2(4, Ground - 3 * Story), new Color("ffe6cf"));
        DrawRooms();
        DrawOccupants();
        DrawLifts();
    }

    private void DrawRooms()
    {
        // The outer walls step back to leave room for planted roof terraces.
        Room(10, 178, 326, "cafe", "fff0cf");
        Room(10, 426, 574, "event-hall", "ffe3c1");
        Room(9, 178, 326, "condo", "fbd8b2", flip: true);
        Room(9, 426, 574, "studio", "9ea5d9", cycle: 9);
        Room(8, 107, 197, "studio", "a9b5de", crop: .70f);
        Room(8, 205, 326, "hotel-room", "ffdfa4");
        Room(8, 426, 574, "condo", "ffdfb5");
        Room(7, 107, 236, "condo", "fbd3a5");
        Room(7, 244, 326, "studio", "807f9f", crop: .84f);
        Room(7, 426, 553, "hotel-room", "fff1cc", flip: true);
        Room(7, 561, 678, "studio", "ffdfbc", crop: 0);
        Room(6, 107, 219, "hotel-room", "d2deff", flip: true, cycle: 2);
        Room(6, 227, 326, "condo", "ffbc94", crop: .15f);
        Room(6, 426, 524, "service-room", "9aa9ce", crop: .89f);
        Room(6, 532, 678, "hotel-room", "ffddac");
        Room(5, 107, 253, "office", "afd6fc");
        Room(5, 261, 326, "security-room", "5385a8", crop: .74f);
        Room(5, 426, 556, "office", "b6c5e0", flip: true);
        Room(5, 564, 678, "studio", "eac39e", crop: .07f);
        Room(4, 6, 134, "office", "8ba6d5", flip: true);
        Room(4, 142, 326, "open-office", "c4ccea");
        Room(4, 426, 579, "event-hall", "f3c59a");
        Room(4, 587, 678, "security-room", "a8c0eb");
        Room(3, 6, 163, "event-hall", "dea897", flip: true);
        Room(3, 171, 326, "office", "94c3e6", cycle: 16);
        Room(3, 426, 552, "open-office", "dce2f8", crop: .03f);
        Room(3, 560, 678, "office", "6e81aa");
        Room(2, 426, 558, "studio", "e2a36f", flip: true);
        Room(2, 566, 730, "cinema", "c2caff");
        Room(1, 426, 563, "cafe", "ffe6c1", flip: true);
        Room(1, 571, 730, "event-hall", "cdc5bc");
        Room(0, 426, 574, "shop", "ffebb6");
        Room(0, 582, 730, "cafe", "ffeabd");
    }

    private void Room(int level, int left, int right, string id, string light, bool flip = false,
        float crop = .5f, int cycle = -1)
    {
        int cell = TowerCanvas.InteriorCell(id);
        var image = id == "open-office" ? _office : _atlas;
        var tile = _atlas.GetSize() / 4;
        var region = id == "open-office"
            ? new Rect2(24, 10, 1720, 704)
            : new Rect2(new Vector2(cell % 4, cell / 4) * tile, tile).Grow(-5);
        int y = Ground - (level + 1) * Story + 2, w = right - left, h = Story - 9;
        float excess = Math.Max(0, region.Size.X - region.Size.Y * w / h);
        region.Position += Vector2.Right * (excess * crop);
        region.Size -= Vector2.Right * excess;
        var tint = new Color(light);
        if (cycle >= 0)
        {
            float t = (float)((_time + cycle) % 24);
            float dim = Mathf.SmoothStep(12, 14, t) - Mathf.SmoothStep(19, 21, t);
            tint = tint.Lerp(new Color("515c8e"), dim);
        }
        DrawTextureRectRegion(image, new Rect2(left, y, flip ? -w : w, h), region, tint);
        DrawRect(new Rect2(left, y, w, 3), new Color("17132777"));
        DrawRect(new Rect2(left, y + h - 2, w, 2), new Color("271b2090"));
    }

    private void DrawOccupants()
    {
        void Walker(int sprite, int floor, int from, int to, double offset, double seconds, double interval)
        {
            double elapsed = (_time + offset) % interval;
            if (elapsed >= seconds) return;
            float t = (float)(elapsed / seconds);
            int x = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
            int feet = Ground - floor * Story - (floor == 0 ? 8 : 9);
            float alpha = Mathf.SmoothStep(0, .05f, t) * (1 - Mathf.SmoothStep(.95f, 1, t));
            int pose = (int)(elapsed * 5.5) % 4;
            DrawRect(new Rect2(x - 6, feet - 1, 12, 2), new Color(0, .04f, .09f, .35f * alpha));
            DrawTextureRect(_people[sprite, pose], new Rect2(x - 8, feet - 29, from < to ? 16 : -16, 29),
                false, new Color(Colors.White, alpha));
        }
        Walker(0, 0, 17, 324, 4, 12, 19);
        Walker(1, 0, 324, 18, 2, 10, 16);
        Walker(2, 0, 18, 324, 14, 11, 23);
        Walker(3, 7, 430, 547, 8, 5, 21);
        Walker(2, 4, 318, 149, 2, 6, 25);
        Walker(3, 0, 435, 563, 9, 6, 18);
    }

    private void DrawLifts()
    {
        for (int bank = 0; bank < 2; bank++)
        {
            float stop = bank == 0 ? 10 : 8;
            float t = (float)((_time + (bank == 0 ? 8 : 18)) % 28);
            float level = stop * (Mathf.SmoothStep(2, 12, t) - Mathf.SmoothStep(16, 26, t));
            int x = Shaft + 5 + bank * 42;
            int y = Ground - Mathf.RoundToInt(level * Story) - 56;
            DrawRect(new Rect2(x + 15, Roof - 4, 1, y - Roof + 4), new Color("758491"));
            DrawRect(new Rect2(x + 19, Roof - 4, 1, y - Roof + 4), new Color("4a5a71"));
            DrawTexture(_car, new Vector2(x, y));
            DrawTexture(_people[bank, 0], new Vector2(x + 10, y + 14));
        }
    }
}
