using Godot;

namespace VerticalDistrict.Game;

/// <summary>Original two-tone steel sledge with an amber handle, on a 16-pixel grid.</summary>
internal static class DemolitionArt
{
    internal static Texture2D Hammer(int scale = 2)
    {
        using var bitmap = Image.CreateEmpty(16 * scale, 16 * scale, false, Image.Format.Rgba8);
        void Stroke(int x, int y, int width, string color) =>
            bitmap.FillRect(new Rect2I(x * scale, y * scale, width * scale, scale), new Color(color));

        for (int i = 0; i < 9; i++)
        {
            Stroke(8 - i, 6 + i, 4, "0a1828");
            Stroke(9 - i, 6 + i, 1, "ffde8c");
            Stroke(10 - i, 6 + i, 1, i < 6 ? "f29c4c" : "c46736");
        }
        Stroke(1, 15, 2, "0a1828");
        // The extra bands at each end distinguish the striking faces from the socket.
        for (int i = 0; i < 8; i++)
        {
            bool face = i is 0 or 1 or 6 or 7;
            int x = 7 + i, y = 1 + i;
            for (int j = 0; j < 5; j++)
                Stroke(x - j, y + j, 2, j switch
                {
                    0 => "effaff",
                    1 or 2 => face ? "b8e4ff" : "82b9de",
                    3 => face ? "75acca" : "527eab",
                    _ => "334e70"
                });
        }
        return ImageTexture.CreateFromImage(bitmap);
    }
}
