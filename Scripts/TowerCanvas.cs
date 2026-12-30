using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>Architectural cutaway and inspection overlays. Simulation state is owned by the session.</summary>
public partial class TowerCanvas : Control
{
    public Main OwnerGame { get; set; } = null!;
    public float Zoom { get; private set; } = .9f;
    private Vector2 _pan;
    private Vector2 _hover;
    private bool _hovering;
    private bool _viewInitialized;
    private object? _overlaySession;
    private string _cachedOverlay = "";
    private ulong _overlayInterval;
    private int _overlayStructure, _overlayTransport;
    private readonly Dictionary<long, int> _overlayValues = [];
    private Control? _buildSidebar, _propertySidebar, _floatingStatus;
    private const int Bay = 27, Story = 64;
    private float _streetHeight = .80f;
    // Leave room under the bars at 75%, while retaining the original 66/76
    // composition at every scale. The backdrop and picking share this origin.
    internal const int WorldTop = 49, WorldBottom = 56;
    private float FrameHeight => Math.Max(1, Size.Y - (66 - WorldTop) - (76 - WorldBottom));
    private float StreetY => 66 - WorldTop + FrameHeight * _streetHeight;
    // Keep the original opening shot at normal scale. The full site is reachable by
    // scrolling or zooming out, independently of the size of the first built wing.
    private float HomeX => Size.X * .492f - ConstructionWorld.LegacyWidth * Bay * Zoom / 2;
    private float RailLeft => _buildSidebar is { Visible: true } ? _buildSidebar.GetGlobalRect().End.X : 0;
    private float RailRight => _propertySidebar is { Visible: true } ? _propertySidebar.GetGlobalRect().Position.X : Size.X;
    private Vector2 Origin => new(Mathf.Round(HomeX + _pan.X),
        Mathf.Round(StreetY + _pan.Y));
    private int _visibleFirst, _visibleEnd;
    private bool VisibleSpan(float left, float right) => left < _visibleEnd * Bay && right > _visibleFirst * Bay;
    private static Color C(string value) => new(value);
    public override void _Ready()
    {
        MouseExited += () => { _hovering = false; QueueRedraw(); };
        Resized += () => { if (!_viewInitialized && Size.X > 100 && Size.Y > 100) ResetView(); QueueRedraw(); };
        MouseDefaultCursorShape = CursorShape.Cross;
    }
    internal void ForgetSession()
    {
        _overlaySession = _roomSession = null;
        _pricedState = default;
        _lobbyState = default;
        _forecastKey = default;
    }

    public void ResetView()
    {
        _viewInitialized = Size.X > 100 && Size.Y > 100;
        if (!_viewInitialized || OwnerGame?.Session == null) return;
        _pan = Vector2.Zero;
        int above = Math.Clamp(OwnerGame.World.Floors.Max() + 1, 1, 12);
        int below = Math.Clamp(-OwnerGame.World.Floors.Min(), 0, 3);
        // The home view frames a street-level section. Taller towers remain navigable by pan and zoom.
        // A remote first development gets the same framing on reload as the original starting plot.
        float center = Size.X * .492f;
        float right = Size.X - 420;
        const float left = 218;
        float fitWidth = 2 * Math.Min(center - left - 12, right - center - 12) / (ConstructionWorld.LegacyWidth * Bay);
        float fitHeight = (FrameHeight - 15) / (Story * (above + below) + 34);
        Zoom = Math.Clamp(Math.Min(fitWidth, fitHeight), .35f, 1.15f);
        _streetHeight = below == 0 ? .8f : Math.Min(.82f, (FrameHeight - 6 - below * Story * Zoom) / FrameHeight);
        var street = OwnerGame.World.Rooms.Where(room => room.Floor == 0).Select(room => room.X).DefaultIfEmpty().Min();
        if (street >= ConstructionWorld.LegacyWidth)
            _pan.X = -Math.Min(street, OwnerGame.World.SiteWidth - ConstructionWorld.LegacyWidth) * Bay * Zoom;
        if (OwnerGame.Session.HasStarterDeck && OwnerGame.World.Floors.Count == 1 &&
            ConstructionWorld.EndBay(GroundFrontage()) == LocalTowerScenario.DeckWidth && RailRight > RailLeft)
            FrameStarterTower();
        QueueRedraw();
    }
    // Both regional starters exceed the width of the normal street view. Include the
    // floor signs and rooftop lift drives between the two sidebars on first entry.
    internal void FrameStarterTower()
    {
        float width = ConstructionWorld.EndBay(GroundFrontage()) * Bay;
        float height = (OwnerGame.World.Floors.Max() + 2) * Story;
        float fitWidth = (RailRight - RailLeft - 24) / (width + 58);
        Zoom = Mathf.Clamp(Math.Min(fitWidth, (StreetY - 12) / height), .1f, 1.15f);
        _pan = new Vector2((RailLeft + RailRight - (width - 58) * Zoom) * .5f - HomeX, 0);
        QueueRedraw();
    }

    public void ChangeZoom(float factor, Vector2? focus = null)
    {
        float fit = (RailRight - RailLeft - 32) / (OwnerGame.World.SiteWidth * Bay);
        float previous = Zoom;
        Zoom = Mathf.Clamp(previous * factor, Mathf.Clamp(fit, .1f, .35f), 2.4f);
        // The bay under the cursor (or the center for keyboard zoom) stays put even
        // when it is thousands of pixels away from the original entrance.
        var pivot = focus ?? new Vector2((RailLeft + RailRight) * .5f, StreetY);
        var offset = new Vector2(Size.X * .492f, StreetY) - pivot;
        _pan = (_pan + offset) * (Zoom / previous) - offset;
        Pan(Vector2.Zero);
    }
    public void Pan(Vector2 amount)
    {
        _pan += amount;
        float width = OwnerGame.World.SiteWidth * Bay * Zoom;
        float cutaway = RailRight - RailLeft;
        // Allow both ends well inside the usable cutaway, then smoothly constrain
        // overscroll as the complete plot comes into view at overview scale.
        float room = Math.Max(0, width - cutaway + 32);
        float margin = Mathf.Lerp(.75f, .5f, Mathf.Clamp(Zoom - 1.4f, 0, 1));
        float travel = room / 2 + Math.Min(cutaway * margin, room);
        float center = (RailRight + RailLeft - width) * .5f - HomeX;
        _pan.X = Mathf.Clamp(_pan.X, center - travel, center + travel);
        _pan.Y = Mathf.Clamp(_pan.Y, (ConstructionWorld.MinFloor - 1) * Story * Zoom, (ConstructionWorld.MaxFloor + 1) * Story * Zoom);
        QueueRedraw();
    }
    public Vector2 CellCenter(int x, int floor) => Origin + new Vector2((x + .5f) * Bay, -(floor + .5f) * Story) * Zoom;
    // A grid line belongs to the cell starting there. Compare against the actual forward
    // transform as well, so floating-point division cannot misassign a snapped boundary.
    internal (int X, int Floor) Cell(Vector2 position)
    {
        int Axis(float point, float origin, int unit)
        {
            int i = Mathf.FloorToInt((point - origin) / (unit * Zoom));
            if (point < origin + i * unit * Zoom) return i - 1;
            return point >= origin + (i + 1) * unit * Zoom ? i + 1 : i;
        }
        var origin = Origin;
        return (Axis(position.X, origin.X, Bay), Axis(-position.Y, -origin.Y, Story));
    }
    internal Vector2 GridCorner(int x, int floor) => Origin + new Vector2(x * Bay, -floor * Story) * Zoom;
    public override void _GuiInput(InputEvent @event)
    {
        if (OwnerGame.BlocksWorldInput) return;
        if (@event is InputEventMouseMotion motion)
        {
            _hover = motion.Position;
            _hovering = true;
            if ((motion.ButtonMask & MouseButtonMask.Middle) != 0) { CancelFloorDrag(); Pan(motion.Relative * (float)OwnerGame.Preferences.DragSensitivity); }
            QueueRedraw();
        }
        if (@event is not InputEventMouseButton button || !button.Pressed) return;
        OwnerGame.ReleaseSearchFocus();
        _hover = button.Position;
        _hovering = true;
        switch (button.ButtonIndex)
        {
            case MouseButton.WheelUp: ZoomStep(1, button.Position); break;
            case MouseButton.WheelDown: ZoomStep(-1, button.Position); break;
            case MouseButton.Right: OwnerGame.SetTool("select"); break;
            case MouseButton.Left:
                // Use the same layer as the preview. A held press cannot remove a second target.
                if (OwnerGame.ActiveTool == "demolish")
                {
                    if ((button.ButtonMask & MouseButtonMask.Middle) == 0 && IsWorldPoint(button.Position))
                    {
                        var hit = Cell(button.Position);
                        OwnerGame.DemolishAt(hit.X, hit.Floor, button.ShiftPressed);
                    }
                    break;
                }
                if (Main.IsTransportTool(OwnerGame.ActiveTool) && !IsWorldPoint(button.Position)) break;
                if (OwnerGame.ActiveTool == "floor" || OwnerGame.IsLobbyTool || OwnerGame.IsSkyTool)
                {
                    if ((button.ButtonMask & MouseButtonMask.Middle) == 0) BeginFloorDrag(button.Position);
                    break;
                }
                if (Main.IsElevatorBuildTool(OwnerGame.ActiveTool) || OwnerGame.ActiveTool == "extend-elevator")
                { BeginTransportDraft(button.Position); break; }
                var cell = Cell(button.Position);
                if (button.DoubleClick && OwnerGame.ActiveTool == "select" && IsWorldPoint(button.Position))
                {
                    if (CarAtPoint(button.Position) is { } hitCar)
                    {
                        OwnerGame.ManageCar(hitCar);
                        break;
                    }
                    if (OwnerGame.ManageElevatorAt(cell.X, cell.Floor)) break;
                }
                if (OwnerGame.ActiveTool == "select" && !(OwnerGame.Managing && OwnerGame.RoomAt(cell.X, cell.Floor) != null)
                    && TryInspectAt(button.Position)) break;
                OwnerGame.ClickAt(cell.X, cell.Floor);
                break;
        }
        AcceptEvent();
        QueueRedraw();
    }
    public override void _Process(double delta)
    {
        if (!OwnerGame.SimulationPaused && !OwnerGame.BlocksWorldInput && RoomMotion) _decorSeconds += delta;
        if (OwnerGame.BlocksWorldInput)
        {
            CancelTransportDraft();
            CancelFloorDrag();
            if (HighLiftActive) OwnerGame.SetTool("select");
            return;
        }
        if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit || OwnerGame.AnalyticsFocused || OwnerGame.ManageFocused) return;
        bool useEdge = OwnerGame.Preferences.EdgeScroll && _hovering && GetWindow().HasFocus()
            && !Input.IsMouseButtonPressed(MouseButton.Middle);
        AdvanceCamera(delta, useEdge ? GetLocalMousePosition() : null);
    }
    private void Rect(float x, float y, float w, float h, string color) => DrawRect(new Rect2(x, y, w, h), C(color));
    private void Caption(Vector2 point, string text, int size, Color color, float width = -1) => DrawString(OwnerGame.Theme.DefaultFont, point, text, HorizontalAlignment.Left, width, size, color);
    public override void _Draw()
    {
        if (OwnerGame?.Session == null) return;
        if ((!_hovering && !HasFloorDrag) || OwnerGame.ActiveTool == "select") OwnerGame.ClearHudPlacement();
        SynchronizeScenery();
        DrawSetTransform(Origin, 0, new Vector2(Zoom, Zoom));
        var left = -Origin.X / Zoom;
        var right = (Size.X - Origin.X) / Zoom;
        var soilHeight = Math.Max(0, (Size.Y - Origin.Y) / Zoom);
        if (soilHeight > 0) DrawEarth(left, right, soilHeight);
        var world = OwnerGame.World;
        var width = world.SiteWidth * Bay;
        _visibleFirst = Math.Max(0, Mathf.FloorToInt(left / Bay) - 1);
        _visibleEnd = Math.Min(world.SiteWidth, Mathf.CeilToInt(right / Bay) + 1);
        var visible = ConstructionWorld.SpanMask(_visibleFirst, _visibleEnd);
        DrawPlot(width);
        for (var f = ConstructionWorld.MinFloor; f <= ConstructionWorld.MaxFloor; f++)
        {
            var y = -(f + 1) * Story;
            if ((y + Story) * Zoom + Origin.Y < 0 || y * Zoom + Origin.Y > Size.Y) continue;
            var coverage = f == 0 ? GroundFrontage() : world.FloorMask(f);
            bool built = coverage != 0;
            if (OwnerGame.ActiveTool != "select" && (coverage & visible) != visible) DrawPlanningGrid(y, width);
            if ((coverage & visible) != 0) DrawShell(y, width, f, coverage);
            if (!OwnerGame.ManageListVisible && (built || f == 0 || OwnerGame.ActiveTool != "select"))
                DrawFloorMarker(y, f, built || f == 0);
        }
        BeginRoomFrame();
        RefreshPassages();
        foreach (var room in OwnerGame.World.Rooms)
        {
            if (room.X >= _visibleEnd || room.X + world.RoomWidth(room) <= _visibleFirst) continue;
            var def = OwnerGame.Catalog.Get(room.DefinitionId);
            var y = -(room.Floor + OwnerGame.World.RoomHeight(room)) * Story;
            if (-room.Floor * Story * Zoom + Origin.Y < 0 || (y - 36) * Zoom + Origin.Y > Size.Y) continue;
            DrawRoom(room, def, OwnerGame.Session.PresentationFor(room.Id));
            DrawOverlay(room, def);
        }
        DrawSkyStructures();
        _visibleFlights.Clear();
        if (OwnerGame.ActiveTool != "inspect-room") DrawTransport();
        DrawSelectedRoute();
        DrawPeople();
        foreach (var flight in _visibleFlights) DrawFlightLayer(flight, 1, Colors.White);
        DrawSkyFronts();
        if (OwnerGame.AnalyticsLevel is int inspected)
        {
            foreach (var (first,end) in ConstructionWorld.Runs(world.FloorMask(inspected) & visible))
                DrawRect(new Rect2(first * Bay, -(inspected + 1) * Story, (end - first) * Bay, Story), C("6be2ff"), false, 2 / Zoom);
        }
        DrawBlueprintFootprints();
        if (OwnerGame.ActiveTool == "demolish")
        {
            DrawSetTransform(Vector2.Zero);
            DrawDemolitionPreview();
            return;
        }
        if (OwnerGame.IsSkyTool) DrawSkyDraft();
        else if (OwnerGame.IsLobbyTool) DrawLobbyPreview();
        else if (OwnerGame.ActiveTool == "floor") DrawFloorPreview();
        else DrawPreview();
        DrawSetTransform(Vector2.Zero);
        if (OwnerGame.ManageListVisible && _buildSidebar != null) DrawManageFloors(_buildSidebar.GetGlobalRect().End.X);
        if (Zoom < .35f && OwnerGame.ActiveTool == "select") DrawBayRuler();
        if ((_hovering || HasFloorDrag) && OwnerGame.ActiveTool != "select")
        {
            if (OwnerGame.IsSkyTool) { DrawSkyFeedback(); return; }
            if (OwnerGame.IsLobbyTool) { DrawLobbyFeedback(); return; }
            if (OwnerGame.ActiveTool == "floor") { DrawFloorFeedback(); return; }
            if (DrawTransportFeedback()) return;
            var cell = Cell(_hover);
            var result = OwnerGame.PreviewAt(cell.X, cell.Floor);
            if (OwnerGame.HudPlacement($"Floor {Main.FloorName(cell.Floor)} · Bay {cell.X+1}", result)) return;
            if (OwnerGame.ActiveTool == "room" && UtilityCatalog.IsRoom(OwnerGame.ActiveDefinition))
            {
                DrawUtilityFeedback(cell.X, cell.Floor, result);
                return;
            }
            var message = (result.Success ? "VALID" : "BLOCKED") + "  ·  " + result.Message;
            var panel = ConstructionHintArea(54);
            DrawRect(panel, C("102631"));
            DrawRect(panel, C(result.Success ? "8ed9bd" : "efa68c"), false, 1);
            Caption(panel.Position + new Vector2(12, 20), message, 12, C(result.Success ? "a5e8cd" : "ffd0bd"), panel.Size.X - 24);
            var price = OwnerGame.ActiveTool == "piece" ? result.CostMinor : OwnerGame.ActiveTool == "room" ? OwnerGame.Catalog.Get(OwnerGame.ActiveDefinition).CostMinor : 0;
            Caption(panel.Position + new Vector2(12, 40), $"Floor {Main.FloorName(cell.Floor)}  ·  bay {cell.X + 1}" + (price > 0 ? "  ·  " + Main.ExactMoney(price) : "  ·  right click to cancel"), 12, C("93b2ba"));
        }
    }
    // The directory covers the normal world labels. Pin compact floor numbers to its edge.
    private void DrawManageFloors(float x)
    {
        float height = Story * Zoom;
        int skip = Math.Max(1,Mathf.CeilToInt(21 / height));
        var selected = OwnerGame.SelectedId is long id ? OwnerGame.World.Rooms.FirstOrDefault(r => r.Id == id) : null;
        foreach (int floor in OwnerGame.World.Floors)
        {
            float y = Mathf.Round(Origin.Y - (floor + 1) * height);
            if (y + height < 0 || y > Size.Y || floor % skip != 0) continue;
            bool active = selected != null && floor >= selected.Floor && floor < selected.Floor + OwnerGame.World.RoomHeight(selected);
            float h = Mathf.Min(height * skip,60);
            y += (height - h) / 2;
            Rect(x,y,36,h,active ? "1d4e72" : "0b1c2fed");
            Rect(x,y,36,1,active ? "68dcff" : "36506a");
            if (active) Rect(x+33,y,3,h,"64dfff");
            DrawString(Main.HeadingFont,new Vector2(x, y+h*.5f+6),floor == 0 ? "G" : floor < 0 ? "B"+(-floor) : floor.ToString(),
                HorizontalAlignment.Center,36,21,C(active ? "70e6ff" : "d1e4f6"));
        }
    }

    // Screen-sized ticks stay legible when the whole parcel fits between the panels.
    private void DrawBayRuler()
    {
        var strip = ConstructionHintArea(32);
        var count = OwnerGame.World.SiteWidth;
        float start = Origin.X, pitch = Bay * Zoom;
        float left = Math.Max(strip.Position.X, start), right = Math.Min(strip.End.X, start + count * pitch);
        if (right <= left) return;
        float y = strip.Position.Y;
        Rect(left, y, right - left, strip.Size.Y, "0c1b2bea");
        Rect(left, y, right - left, 1, "547798");
        foreach (var (first, end) in ConstructionWorld.Runs(GroundFrontage()))
        {
            float a = Math.Max(left, start + first * pitch), b = Math.Min(right, start + end * pitch);
            if (a < b) Rect(a, y - 2, b - a, 4, "6cd3ff");
        }
        void Mark(int number, float x)
        {
            if (x < left || x > right || right - left < 44) return;
            Rect(Mathf.Round(x) - 1, y, 2, 7, "93defd");
            DrawString(OwnerGame.Theme.DefaultFont, new Vector2(Math.Clamp(x - 22, left, right - 44), y + 24),
                number.ToString(), HorizontalAlignment.Center, 44, 15, C("d3eaff"));
        }
        Mark(1, start);
        for (int i = 8; i < count; i += 8)
        {
            float x = start + i * pitch;
            if (x < left || x > right) continue;
            if (i % 32 == 0 && (count - i) * pitch >= 56) Mark(i, x);
            else Rect(Mathf.Round(x), y, 1, 4, "7396b7");
        }
        Mark(count, start + count * pitch);
    }

    private Rect2 ConstructionHintArea(float height)
    {
        float left = _buildSidebar is { Visible: true } ? _buildSidebar.GetGlobalRect().End.X + 12 : 12;
        float right = _propertySidebar is { Visible: true } ? _propertySidebar.GetGlobalRect().Position.X - 12 : Size.X - 12;
        float bottom = Size.Y - 12;
        if (OwnerGame.UtilityViewBar.Visible)
            bottom = Math.Min(bottom, OwnerGame.UtilityViewBar.GetGlobalRect().Position.Y - GlobalPosition.Y - 8);
        if (_floatingStatus is { Visible: true } && _floatingStatus.GetChildren().OfType<Control>().Any(c => c.Visible))
            bottom = Math.Min(bottom, _floatingStatus.GetGlobalRect().Position.Y - GlobalPosition.Y - 8);
        return new Rect2(left, Math.Max(2, bottom - height), Math.Max(40, right - left), height);
    }

    public void SetHudBounds(Control construction, Control property, Control floating)
    { _buildSidebar = construction; _propertySidebar = property; _floatingStatus = floating; }
    private void DrawBlueprintFootprints()
    {
        foreach (var stage in OwnerGame.DraftPlacements)
        {
            if (stage.Tool is "floor" or "lobby" or "sky-lobby" or "skybridge")
            {
                foreach (var (first, end) in ConstructionWorld.Runs(stage.Added))
                {
                    var placed = new Rect2(first * Bay, -(stage.Floor + stage.Height) * Story, (end - first) * Bay, stage.Height * Story);
                    DrawRect(placed, new Color("467a9580"));
                    DrawRect(placed.Grow(-1), new Color("b8f3fc"), false, 2);
                    DrawDashedLine(placed.End - new Vector2(placed.Size.X, 4), placed.End - new Vector2(0, 4), C("b8f3fc"), 2, 8);
                }
                continue;
            }
            var definition = OwnerGame.Catalog.Get(stage.Definition);
            var rect = new Rect2(stage.X * Bay, -(stage.Floor + definition.Height) * Story, definition.Width * Bay, definition.Height * Story);
            DrawRoomGhost(definition, stage.X, stage.Floor, C("a7dbff9a"));
            DrawRect(rect, new Color("467a9580"));
            DrawRect(rect.Grow(-1), new Color("b8f3fc"), false, 2);
            Caption(rect.Position + new Vector2(5, 19), definition!.Name, 11, C("f2ffff"), rect.Size.X - 8);
        }
    }

    private void DrawRoomGhost(FacilityDefinition d, int x, int floor, Color tint)
    {
        var image = RoomPreview(d, x, floor);
        var origin = new Vector2(x * Bay + 2, -(floor + d.Height) * Story + 3);
        if (_passages.Count == 0) { DrawTexture(image, origin, tint); return; }
        // A room preview on an existing route must leave each installed flight or
        // shaft visible. Clip in native pixels so the furnishings stay aligned.
        var frame = new Rect2(origin, image.GetSize());
        for (int level = floor; level < floor + d.Height; level++)
        foreach (var (first, end) in RoomSpans(x, level, d.Width))
        {
            var slice = frame.Intersection(new Rect2(first * Bay, -(level + 1) * Story, (end - first) * Bay, Story));
            if (slice.HasArea()) DrawTextureRectRegion(image, slice, new Rect2(slice.Position - origin, slice.Size), tint);
        }
    }

    private void DrawPreview()
    {
        if (OwnerGame.ActiveTool == "extend-elevator") DrawElevatorHandles();
        if (!_hovering || OwnerGame.ActiveTool == "select") return;
        if (DrawTransportDraft()) return;
        var cell = Cell(_hover);
        if (OwnerGame.ActiveTool == "piece") { DrawPieceGhost(cell.X, cell.Floor); return; }
        var validation = OwnerGame.PreviewAt(cell.X, cell.Floor);
        var x = cell.X * Bay;
        var y = -(cell.Floor + 1) * Story;
        var w = Bay;
        var h = Story;
        if (OwnerGame.ActiveTool == "room")
        {
            var d = OwnerGame.Catalog.Get(OwnerGame.ActiveDefinition);
            w = d.Width * Bay; h = d.Height * Story; y = -(cell.Floor + d.Height) * Story;
            if (d.Utility != null && validation.Success && !OwnerGame.MovingUtility.HasValue)
                DrawUtilityBenefits(cell.X, cell.Floor);
            DrawRoomGhost(d, cell.X, cell.Floor, C(validation.Success ? "edffeacd" : "fa969472"));
        }
        if (OwnerGame.ActiveTool == "inspect-room" && OwnerGame.RoomAt(cell.X, cell.Floor) is { } room)
        {
            x = room.X * Bay; h = OwnerGame.World.RoomHeight(room) * Story;
            y = -room.Floor * Story - h; w = OwnerGame.World.RoomWidth(room) * Bay;
        }
        else if (OwnerGame.ActiveTool == "remove-floor" && OwnerGame.World.HasFloor(cell.Floor, cell.X))
        {
            foreach (var (first, end) in ConstructionWorld.Runs(OwnerGame.World.FloorMask(cell.Floor)))
                DrawRect(new Rect2(first * Bay, y, (end - first) * Bay, Story), C(validation.Success ? "ffd07d" : "efa68c"), false, 2);
            return;
        }
        var color = C(validation.Success ? "a5e8cd" : "efa68c");
        DrawRect(new Rect2(x, y, w, h), new Color(color, .20f));
        DrawRect(new Rect2(x, y, w, h), color, false, 2);
        if (OwnerGame.ActiveTool != "inspect-room")
            Caption(new Vector2(x + 5, y + 25), validation.Success ? "+" : "×", 22, color);
    }

    private void DrawOverlay(RoomInstance room, FacilityDefinition definition)
    {
        if (OwnerGame.Overlay is "None" or "Traffic") return;
        if (OwnerGame.Overlay == "Utilities") { DrawServiceMap(room, definition); return; }
        var session = OwnerGame.Session; var op = session.OperationFor(room.Id);
        ulong interval = Time.GetTicksMsec() / 300;
        if (_overlaySession != session.RuntimeIdentity || _cachedOverlay != OwnerGame.Overlay || _overlayInterval != interval
            || _overlayStructure != session.World.TopologyVersion || _overlayTransport != session.Transport.TopologyVersion)
        {
            _overlaySession = session.RuntimeIdentity; _cachedOverlay = OwnerGame.Overlay; _overlayInterval = interval;
            _overlayStructure = session.World.TopologyVersion;
            _overlayTransport = session.Transport.TopologyVersion;
            _overlayValues.Clear();
        }
        if (!_overlayValues.TryGetValue(room.Id, out int value))
        {
            value = OwnerGame.Overlay switch
            {
                "Access" => session.IsAccessible(room.Id) ? 100 : 0,
                "Services" => op?.Cleanliness ?? 0,
                "Condition" => op?.Condition ?? 0,
                "Tenants" => session.Rules.For(definition.Id)?.Capacity is > 0 and var capacity
                    ? Math.Clamp(session.Occupancy(room.Id) * 100 / capacity, 0, 100) : -1,
                "Satisfaction" => session.DemandFor(room.Id).Satisfaction,
                _ => -1
            };
            _overlayValues[room.Id] = value;
        }
        if (value < 0) return;
        var color = C("e07d61").Lerp(C("62c69e"), value / 100f);
        int height = OwnerGame.World.RoomHeight(room) * Story;
        var area = new Rect2(room.X * Bay + 2, -room.Floor * Story - height + 4, OwnerGame.World.RoomWidth(room) * Bay - 4, height - 10);
        DrawRect(area, new Color(color, .32f));
        var caption = OwnerGame.Overlay switch
        {
            "Satisfaction" => value + "/100", _ => value + "%"
        };
        var badge = OwnerGame.Overlay == "Satisfaction" ? 56 : 38;
        var band = RoomSignBand(room);
        if (band.Width < badge + 4) return;
        DrawRect(new Rect2(band.X + 3, area.Position.Y + 2, badge, 17), C("142431"));
        Caption(new Vector2(band.X + 6, area.Position.Y + 15), caption, 12, Colors.White);
    }
    private void DrawTransport()
    {
        var banks = OwnerGame.Session.Transport.Banks.ToDictionary(b => b.Definition.Id);
        var cars = OwnerGame.Session.Transport.Cars;
        // Draw the automatic machinery behind active shafts. Existing stacked
        // banks retain their actual landings, even when the shafts touch.
        var occupants = cars.ToLookup(c => (c.BankId, c.X));
        var lanes = banks.Values.Where(b => OwnerGame.ShowShaft(b.Definition.Id))
            .SelectMany(b => TransportSystem.ShaftDefinitions(b.Definition).DistinctBy(s => s.X)
                .Select(s => (Bank: b, s.X, Cars: occupants[(b.Definition.Id, s.X)]))).ToArray();
        foreach (var (bank, column, installed) in lanes)
        {
            var d = bank.Definition;
            bool off = bank.IsOutOfService || installed.All(c => c.PowerLost || c.IsOutOfService);
            int frame = off ? 4 : installed.Any(c => c.State == CarState.Traveling) ? (int)(OwnerGame.Session.Tick % 4) : 0;
            DrawMachineRoom(d.TypeId, column, d.MachineryFloor, OwnerGame.Session.Transport.LaneWidth(d),
                frame, off ? C("a1878a") : Colors.White);
        }
        foreach (var (bank, column, installed) in lanes)
        {
            var d = bank.Definition; var x = column * Bay;
            var large = HighCapacityLift.Find(d.TypeId);
            var width = OwnerGame.Session.Transport.LaneWidth(d) * Bay;
            if (!VisibleSpan(x, x + width)) continue;
            var equipment = OwnerGame.Session.Transport.MaintenanceFor(d.Id);
            for (var floor = d.MinFloor; floor <= d.MaxFloor; floor++)
            {
                var y = -(floor + 1) * Story;
                if (y * Zoom + Origin.Y > Size.Y || (y + Story) * Zoom + Origin.Y < 0) continue;
                bool door = installed.Any(c => Array.BinarySearch(c.RunningStops, floor) >= 0);
                if (large != null)
                    HighLiftTile(large, "shaft", door ? 0 : 1, new Rect2(x, y, width, Story));
                else DrawLiftShaft(bank, column, floor, width, door);
                if (equipment?.WarnedAt != null && floor == d.MinFloor)
                {
                    Rect(x + width - 2, y + 4, 10, 12, equipment.Faulted ? "9c5541" : "96743c");
                    Caption(new Vector2(x + width, y + 14), "!", 11, C("fff1cb"));
                }
            }
        }
        foreach (var (owner, column, installed) in lanes)
        {
            if (!installed.Any() || !VisibleSpan(column * Bay, (column + OwnerGame.Session.Transport.LaneWidth(owner.Definition)) * Bay)) continue;
            var large = HighCapacityLift.Find(owner.Definition.TypeId);
            int depth = installed.Max(c => c.Slot);
            foreach (var car in installed)
            {
                var area = CarDrawingRect(car, owner.Definition, depth);
                if (area.Position.Y * Zoom + Origin.Y > Size.Y || area.End.Y * Zoom + Origin.Y < 0) continue;
                if (large != null) DrawLargeCar(large, car, area, owner.IsOutOfService);
                else DrawLiftCar(car, area);
                if (depth > 1 && Zoom >= 1.65f && area.Size.X >= 4)
                {
                    float center = area.GetCenter().X;
                    Rect(area.Position.X, area.Position.Y - 12, area.Size.X, 9, "091725");
                    Caption(new Vector2(center - 2, area.Position.Y - 5), car.Slot.ToString(), 7, C("d5efff"));
                }
                if (OwnerGame.SelectedBankId == car.BankId && (OwnerGame.SelectedCarId ?? 1) == car.CarId
                    || OwnerGame.SelectedPersonId is { } personId && car.PassengerIds.Contains(personId))
                    DrawRect(area.Grow(1), C("b1f0cc"), false, depth == 1 ? 2 : 1);
            }
        }
        foreach (var stair in OwnerGame.Session.Transport.Stairs)
        {
            var color = stair.Direction == 0 ? C("d7d9d4") : C("ddb976");
            var width = OwnerGame.Session.Transport.ConnectionWidth(stair) * Bay;
            if (!VisibleSpan(stair.X * Bay, stair.X * Bay + width)) continue;
            var (start, floors) = VisibleStairRun(stair.X, stair.LowerFloor);
            float y = -stair.LowerFloor * Story;
            if (y * Zoom + Origin.Y < 0 || (y - floors * Story - 43) * Zoom + Origin.Y > Size.Y) continue;
            if (stair.LowerFloor == start)
                DrawStairwell(stair.X, stair.LowerFloor, width, stair.Direction, color, floors, stair.PowerLost);
            if (OwnerGame.SelectedConnection == (stair.LowerFloor, stair.X))
            {
                int height = Story;
                DrawRect(new Rect2(stair.X * Bay, -stair.LowerFloor * Story - height, width, height), C("b1f0cc"), false, 2);
            }
        }
    }
    private void DrawPeople()
    {
        var journeys = OwnerGame.Session.Transport.Journeys.ToDictionary(j => j.PersonId);
        var people = PersonVisuals(journeys);
        foreach (var visual in people)
            if (visual.Pose == PersonPose.Type) DrawOccupiedMonitor(this, visual);
        // The corridor runs in front of the room. Keep queue markers and the
        // selected person readable even when the counter or the aisles are full.
        foreach (var visual in people)
            if (visual.Pose != PersonPose.Wait && OwnerGame.SelectedPersonId != visual.Person.Id) DrawResident(this, visual);
        foreach (var visual in people)
            if (visual.Pose == PersonPose.Wait && OwnerGame.SelectedPersonId != visual.Person.Id) DrawResident(this, visual);
        foreach (var visual in people)
        {
            var person = visual.Person; var journey = visual.Journey;
            var x = visual.Position.X; var y = visual.Position.Y;
            if (OwnerGame.SelectedPersonId == person.Id)
            {
                DrawResident(this, visual);
                DrawRect(visual.Pose == PersonPose.Spectator ? new Rect2(x - 5, y - 13, 11, 14) :
                    new Rect2(x - 7, y - 30, 14, 32), C("b1f0cc"), false, 1.5f);
                Caption(new Vector2(x - 8, y - 34), "#" + person.Id, 10, C("b1f0cc"));
            }
            else if (Zoom >= .65f && visual.Pose != PersonPose.Spectator) DrawActivityMark(person, journey, visual.Position.Round());
        }
        if (OwnerGame.Overlay == "Traffic")
            foreach (var group in journeys.Values.Where(j => j.State == JourneyState.Waiting).GroupBy(j => j.Floor))
                Caption(new Vector2(Math.Min(OwnerGame.World.SiteWidth * Bay, (RailRight - Origin.X) / Zoom) - 140, -group.Key * Story - 22), $"{group.Count()} WAITING", 12, C("f0c889"));
    }
}
