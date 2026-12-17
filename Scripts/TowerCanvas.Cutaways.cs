using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static bool CutawayQueue(RoomPresentation view, PersonState person, int width, int height, Vector2 origin,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        // Reservations are drawn only when the actual journey has arrived.
        // Leave the central doorway free and stagger deep queues on the apron.
        int rank = 0;
        while (rank < view.OutsideQueue && view.WaitingOutside[rank].Id != person.Id) rank++;
        int lanes = Math.Max(1, (width - 18) / 22);
        int side = rank%2 == 0 ? 1 : -1;
        position = origin + new Vector2(width/2 + side*(10+11*(rank/2%lanes)), height-1-5*(rank/(2*lanes)));
        left = side == 1;
        pose = PersonPose.Wait;
        return rank < view.OutsideQueue;
    }
}
