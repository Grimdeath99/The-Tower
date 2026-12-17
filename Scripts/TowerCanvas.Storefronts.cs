using Godot;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static Texture2D Storefront(string id, bool passage) =>
        RoomSprites.Get("props-fronts", id + (passage ? "-passage" : "-closed"));

    private static Texture2D LettingBoard(bool sale, bool home) =>
        RoomSprites.Get("props-states", sale ? "sale-board" : home ? "rent-board" : "lease-board");
}
