using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private Texture2D? _interiorAtlas;
    private Texture2D? _skyline;
    private Texture2D? _openOffice;
    private static readonly Dictionary<string, int> InteriorCells = new()
    {
        ["lobby"] = 0, ["office"] = 1, ["studio"] = 2, ["cafe"] = 3,
        ["hotel-room"] = 4, ["service-room"] = 5, ["shop"] = 6, ["condo"] = 7,
        ["cinema"] = 8, ["event-hall"] = 9, ["parking"] = 10, ["utility-room"] = 11,
        ["security-room"] = 12, ["public-restroom"] = 13, ["subway"] = 14, ["dock"] = 15
    };

    public static int InteriorCell(string id) => InteriorCells.GetValueOrDefault(id, -1);

    private static Texture2D? IllustratedTexture(string path)
    {
        if (!ResourceLoader.Exists(path)) return null;
        var image = ResourceLoader.Load<Texture2D>(path);
        return image == null ? null : new CanvasTexture
        { DiffuseTexture = image, TextureFilter = TextureFilterEnum.Nearest };
    }

    private void LoadCutawayArtwork()
    {
        _interiorAtlas = IllustratedTexture("res://Assets/Cutaway/interiors.png");
        _skyline = IllustratedTexture("res://Assets/Cutaway/skyline.png");
        _openOffice = IllustratedTexture("res://Assets/Cutaway/office.png");
    }

    private bool DrawIllustratedInterior(RoomInstance room, Rect2 destination)
    {
        int index = InteriorCell(room.DefinitionId);
        if (_interiorAtlas == null || index < 0) return false;
        var tile = _interiorAtlas.GetSize() / 4;
        var source = new Rect2(new Vector2(index % 4, index / 4) * tile, tile).Grow(-4);
        // A slightly closer crop on alternating furnished bays varies the elevation while
        // keeping the finished floor and the furniture in the same registered position.
        if (room.DefinitionId is "office" or "hotel-room" or "studio" or "condo" or "cafe")
        {
            float trim = source.Size.Y * ((room.X + room.Floor + 32) % 3) * .056f;
            source.Position += new Vector2(0, trim);
            source.Size -= new Vector2(0, trim);
        }
        // Avoid compressing a broad scene into a narrow utility room. Adjacent copies see different bays.
        float wantedWidth = source.Size.Y * destination.Size.X / destination.Size.Y;
        if (wantedWidth < source.Size.X)
        {
            float offset = (room.X + room.Floor + 32) % 3 * .28f + .2f;
            source.Position += new Vector2((source.Size.X - wantedWidth) * offset, 0);
            source.Size = new Vector2(wantedWidth, source.Size.Y);
        }
        bool underground = room.Floor < 0;
        Color tint = underground ? C("d6dde4") : (room.Id % 4) switch
        {
            0 => C("f2f6fc"), 1 => C("fff3dc"), 2 => Colors.White, _ => C("efeff2")
        };
        if (room.DefinitionId == "office" && _openOffice != null && (room.X + room.Floor) % 3 == 0)
        {
            var size = _openOffice.GetSize();
            DrawTextureRectRegion(_openOffice, destination,
                new Rect2(size * new Vector2(.03f, .08f), size * new Vector2(.77f, .90f)), tint);
            return true;
        }
        if (room.DefinitionId == "hotel-room" && room.X % 2 == 0)
        {
            destination.Size *= new Vector2(-1, 1);
            tint = C("dbedff");
        }
        DrawTextureRectRegion(_interiorAtlas, destination, source, tint);
        return true;
    }

    private bool DrawIllustratedSky(float daylight)
    {
        if (_skyline == null || OwnerGame.Session.LocationId != "tokyo" || OwnerGame.Session.SiteId != "central") return false;
        var textureSize = _skyline.GetSize();
        float horizon = Math.Min(Origin.Y, Size.Y + Math.Max(0, Origin.Y - Size.Y) * .27f);
        float scale = Math.Max(Size.X / textureSize.X, Size.Y * _streetHeight / textureSize.Y);
        var size = new Vector2(textureSize.X * scale, Math.Min(textureSize.Y * scale, Size.Y * _streetHeight * 1.16f));
        float offset = Mathf.Clamp(_pan.X * .085f, -Math.Max(0, (size.X - Size.X) / 2), Math.Max(0, (size.X - Size.X) / 2));
        var light = C("566684").Lerp(Colors.White, daylight);
        var area = new Rect2((Size.X - size.X) / 2 + offset, horizon - size.Y, size.X, size.Y);
        // Continue the upper sky above the image when the camera travels to higher storeys.
        if (area.Position.Y > 0)
        {
            float elevation = Math.Min(1, area.Position.Y / (Size.Y * 2));
            const int bands = 24;
            for (int i = 0; i < bands; i++)
            {
                var tint = C("b99bec").Lerp(C("5f81dc"), elevation * (1f - (float)i / bands));
                DrawRect(new Rect2(0, Size.Y * i / bands, Size.X, Mathf.Ceil(Size.Y / bands) + 1), tint * light);
            }
        }
        DrawTextureRect(_skyline, area, false, light);
        return true;
    }
}
