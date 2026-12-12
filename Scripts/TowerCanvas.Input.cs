using Godot;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Only steps initiated by the player scale with the preference. Home, programmatic
    // framing and inspecting an entity keep their established world transforms.
    internal void ZoomStep(int steps) =>
        ChangeZoom(Mathf.Pow(1.1f, (float)OwnerGame.Preferences.ZoomSensitivity * steps));

    internal void AdvanceCamera(double delta, Vector2? edgePointer)
    {
        if (Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt) || Input.IsKeyPressed(Key.Meta)) return;
        var camera = OwnerGame.Preferences;
        var keys = new Vector2(Input.GetAxis("vd_move_right", "vd_move_left"),
            Input.GetAxis("vd_move_down", "vd_move_up"));
        if (!keys.IsZeroApprox()) Pan(keys.LimitLength() * (float)delta * camera.PanSpeed);
        else if (camera.EdgeScroll && edgePointer is Vector2 point)
        {
            var edge = EdgeDirection(point);
            if (!edge.IsZeroApprox()) Pan(edge * (float)delta * camera.EdgeSpeed);
        }
    }

    // The left and right scrolling edges belong to the visible cutaway, not to the
    // desktop. A cursor parked over a menu, search result or status bar cannot pan.
    internal Vector2 EdgeDirection(Vector2 local)
    {
        if (!IsWorldPoint(local)) return Vector2.Zero;
        const int edge = 14;
        float left = _buildSidebar is { Visible: true } ? _buildSidebar.GetRect().End.X : 0;
        float right = _propertySidebar is { Visible: true } ? _propertySidebar.GetRect().Position.X : Size.X;
        if (local.X < left || local.X >= right) return Vector2.Zero;
        var direction = new Vector2(local.X < left + edge ? 1 : local.X >= right - edge ? -1 : 0,
            local.Y < edge ? 1 : local.Y >= Size.Y - edge ? -1 : 0);
        return direction.LimitLength();
    }
}
