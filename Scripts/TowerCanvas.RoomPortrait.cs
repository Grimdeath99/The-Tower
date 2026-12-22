using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static void Rect(CanvasItem surface, float x, float y, float w, float h, string color) =>
        surface.DrawRect(new Rect2(x, y, w, h), C(color));

    // Reuse the same native furniture, state layers and actors at the inspector's
    // refresh rate. The entire room fits the panel, including both ends of a hall.
    internal void DrawRoomPortrait(Control surface, RoomPresentation view)
    {
        var room = view.Room;
        var art = RoomArtwork(view);
        var size = art.GetSize();
        if (room.LobbyHeight.HasValue) size.X = OwnerGame.World.RoomWidth(room) * Bay;
        float scale = Math.Min(surface.Size.X / size.X, surface.Size.Y / size.Y);
        if (scale <= 0) return;
        var offset = ((surface.Size - size * scale) * .5f).Round();
        surface.DrawRect(new(Vector2.Zero, surface.Size), C("101d2c"));
        surface.DrawSetTransform(offset, 0, Vector2.One * scale);
        surface.DrawTexture(art, Vector2.Zero, RoomLight(view));
        if (room.LobbyHeight.HasValue)
        {
            int bays = OwnerGame.World.RoomWidth(room);
            for (int section = LobbySection; section < bays; section += LobbySection)
            {
                var next = LobbyArtwork(room, Math.Min(LobbySection, bays - section), false);
                surface.DrawTexture(next, new Vector2(section * Bay, 0), RoomLight(view));
            }
        }

        if (_postWorld != OwnerGame.Session.RuntimeIdentity) BeginOccupantPass();
        var origin = new Vector2(room.X * Bay + (room.LobbyHeight.HasValue ? 0 : 2),
            -room.Floor * Story - size.Y - (room.LobbyHeight.HasValue ? 6 : 5));
        DrawPieces(surface, view, origin, true);
        DrawRoomDetails(surface, 0, 0, art.GetWidth(), art.GetHeight(), view);
        void DrawActor(PersonState person)
        {
            if (OwnerGame.Session.Transport.JourneyFor(person.Id) is not { } journey) return;
            Vector2 point;
            PersonPose pose;
            bool left;
            if (journey.State is JourneyState.Walking or JourneyState.Waiting)
            {
                point = new((float)((journey.X + .5) * Bay), -room.Floor * Story - 7);
                pose = journey.State == JourneyState.Walking ? PersonPose.Walk : PersonPose.Wait;
                left = journey.RemainingRoute?.FirstOrDefault() is { } leg && leg.ToX < leg.FromX;
            }
            else if (journey.State != JourneyState.Arrived ||
                !TryOccupantPost(view, person, null, out point, out pose, out left)) return;
            point -= origin;
            if (point.X < 0 || point.X >= size.X) return;
            var visual = new PersonVisual(person, journey, point, pose, left);
            if (pose == PersonPose.Type) DrawOccupiedMonitor(surface, visual);
            DrawResident(surface, visual);
        }
        foreach (var actor in view.Occupants) DrawActor(actor);
        foreach (var actor in view.WaitingOutside) DrawActor(actor);
        surface.DrawSetTransform(Vector2.Zero);
    }
}
