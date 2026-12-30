using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Five-bay offices cycle through every style horizontally and vertically.
    // A proposed room and its saved counterpart have the same location.
    private static int StandardOfficeStyle(int x, int floor) => Mathf.PosMod(x / 5 + floor * 7, 20);

    // These stores share the aisle, checkout, and full-width roller layout.
    internal const int StoreVariantCount = 20;
    internal static bool HasStoreVariants(string id) =>
        id is "shop" or "video-games" or "sporting-goods" or "clothing-store" or "shoe-store"
            or "childrens-clothing" or "bags-luggage" || HasTwinRegisters(id);

    private static bool CompactStore(RoomInstance room) =>
        room.LegacyShop || room.LegacyElectronics || room.LegacyVideoGames || room.LegacySportingGoods ||
        room.LegacyComputerStore || room.LegacyClothingStore || room.LegacyShoeStore ||
        room.LegacyChildrensClothing || room.LegacyBagsLuggage;

    private static int StoreStyle(int width, int x, int floor) =>
        Mathf.PosMod(x / width + floor * 7, StoreVariantCount);

    // Compact stores keep the same design sequence as their full-size counterparts.
    private int StoreStyle(RoomInstance room) =>
        StoreStyle(OwnerGame.Catalog.Get(room.DefinitionId).Width, room.X, room.Floor);

    private Texture2D StoreArt(RoomInstance room, bool closed)
    {
        bool compact = CompactStore(room);
        string prefix = compact ? (closed ? "compact-closed-" : "compact-") : (closed ? "closed-" : "day-");
        return RoomSprites.Get(room.DefinitionId, prefix + StoreStyle(room));
    }

    public Texture2D RoomPreview(FacilityDefinition definition, int x = 0, int floor = 0) =>
        Interior(definition, false, definition.Office is { } office ? OfficeArt.Style(office, x, floor)
            : definition.Id == "office" ? StandardOfficeStyle(x, floor)
            : HasStoreVariants(definition.Id) ? StoreStyle(definition.Width, x, floor) : 0);

    internal Texture2D RoomArtwork(RoomPresentation view)
    {
        var room = view.Room;
        if (room.DefinitionId == "subway")
            return room.LegacySubway ? SubwayArt.Compact(OwnerGame.Session.LocationId)
                : SubwayArt.IsDark(view) ? SubwayArt.Closed(OwnerGame.Session.LocationId)
                : SubwayArt.Preview(OwnerGame.Session.LocationId);
        if (room.LobbyHeight.HasValue) return LobbyArtwork(room);
        if (HasStoreVariants(room.DefinitionId)) return StoreArt(room, false);
        var definition = OwnerGame.Catalog.Get(room.DefinitionId);
        // The per-design motion sheet sits over the original furnishings.
        if (definition.Local != null) return RoomPreview(definition);
        if (definition.Utility!=null) return UtilityFrame(view);
        if (HotelCatalog.Find(definition.Id) is { } hotel) return HotelInterior(hotel, view);
        if (definition.Leisure != null) return LeisureInterior(definition, view);
        if (definition.Service != null) return ServiceInterior(definition, view);
        if (definition.Office != null) return OfficeInterior(definition, view);
        if (DecorCatalog.IsSmallRoom(definition.Id)) return SmallDecorInterior(view, DecorCatalog.Get(definition.Id));
        if (DecorCatalog.IsRoom(definition.Id)) return DecorInterior(definition.Id,
            view.SpriteState == RoomVisualState.Closed ? 0 : DecorFrame(DecorCatalog.Get(definition.Id)));
        int style = room.DefinitionId == "office" ? StandardOfficeStyle(room.X, room.Floor)
            : definition.Residential != null || room.DefinitionId == "hotel-room"
            ? (int)((room.Id + room.Floor * 7 + 300) % 3) : 0;
        bool bare = view.SpriteState == RoomVisualState.Vacant && room.DefinitionId != "hotel-room";
        bool bedDown = definition.Residential != null && HomePlanFor(definition).Foldaway && !bare && HomeBedtime;
        return Interior(definition, bare, style, bedDown);
    }

    private Texture2D Interior(FacilityDefinition definition, bool bare, int style, bool bedDown = false)
    {
        if (definition.Utility!=null) return RoomSprites.Get(definition.Id,"utility-0");
        if (definition.Id == "subway") return SubwayArt.Preview(OwnerGame?.Session?.LocationId ?? "tokyo");
        if (DecorCatalog.IsRoom(definition.Id)) return DecorInterior(definition.Id, 0);
        if (definition.Leisure is { } venue) return LeisureArt.Interior(venue, 0, "quiet", 0);
        if (definition.Service is { } service) return ServiceArt.Interior(service, 0, "quiet", 0, 0);
        if (definition.Office is { } office) return OfficeArt.Interior(office, 0, bare ? "vacant" : "quiet", style);
        string state = bedDown ? "night" : bare ? "vacant" : "day";
        string variant = $"{state}-{style}";
        if (definition.Id == "souvenir-shop" && OwnerGame?.Session?.LocationId is { Length: > 0 } city &&
            RoomSprites.Has(definition.Id, $"{city}-{variant}"))
            variant = $"{city}-{variant}";
        return RoomSprites.Get(definition.Id, variant);
    }

    private void DrawRoom(RoomInstance room, FacilityDefinition definition, RoomPresentation view)
    {
        if (room.LobbyHeight.HasValue)
        {
            DrawLobby(room, view);
            return;
        }
        int height = OwnerGame.World.RoomHeight(room);
        int x = room.X * Bay + 2, y = -(room.Floor + height) * Story + 3;
        int w = OwnerGame.World.RoomWidth(room) * Bay - 3, h = height * Story - 8;
        var frame = new Rect2(x, y, w, h);
        DrawTexture(RoomArtwork(view), frame.Position, RoomLight(view));
        DrawPieces(this, view, Vector2.Zero);
        DrawRoomDetails(this, x, y, w, h, view);
        DrawRect(new Rect2(x, y, w, 2), new Color("12171b90"));
        DrawRect(new Rect2(x + w - 1, y + 1, 1, h - 1), C("17191b"));
        DrawRect(new Rect2(x, y + h - 2, w, 2), new Color("231f1aa6"));
        bool lounge = definition.Id == "cafe" && room.Floor >= 5 && room.Floor == OwnerGame.World.Floors.Max()
            && !OwnerGame.World.Rooms.Any(r => r.Floor == room.Floor && r.DefinitionId == "cafe" && r.X < room.X);
        if (definition.Operations.Model == "Office")
            DrawCompanySign(view, y);
        else if (lounge)
        {
            var band = RoomSignBand(room);
            if (band.Width >= 86)
            {
                Rect(band.X + 7, y + 4, 79, 16, "242529"); Rect(band.X + 7, y + 19, 79, 1, "b69c67");
                Caption(new Vector2(band.X + 10, y + 16), "SKY LOUNGE", 12, C("ffe3a2"));
            }
        }
        else if (OwnerGame.SelectedId == room.Id && Zoom >= .75f && view.SpriteState != RoomVisualState.Vacant
            && definition.Leisure == null && definition.Service == null && definition.Office == null
            && definition.Id != "subway" && !HasStoreVariants(definition.Id) && !DecorCatalog.IsSmallRoom(definition.Id))
        {
            string name = definition.Id switch
            {
                "hotel-room" => "Hotel", "security-room" => "Security",
                "service-room" => "Depot", "public-restroom" => "WC", "utility-room" => "Utilities",
                "lobby" => "Lobby", "cafe" => "Café", "event-hall" => "Event hall",
                "atrium" => "Atrium", "condo" => "Condo", "dock" => "Dock",
                _ => definition.Name
            };
            int font = 10;
            var band = RoomSignBand(room);
            if (band.Width > 10)
            {
                float labelWidth = Math.Min(band.Width - 6, 8 + OwnerGame.Theme.DefaultFont.GetStringSize(name, fontSize: font).X);
                DrawRect(new Rect2(band.X + 2, y + 1, labelWidth, 12), new Color(C("263c3a"), .92f));
                Caption(new Vector2(band.X + 5, y + 11), name, font, C("f2ead4"), band.Width - 10);
            }
        }
        if (OwnerGame.SelectedId == room.Id)
            DrawRect(new Rect2(x - 1, y - 1, w + 2, h + 2), C(OwnerGame.Managing ? "5be4ff" : "ffcd77"), false, OwnerGame.Managing ? 3 / Zoom : 2);
    }
}
