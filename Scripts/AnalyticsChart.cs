using Godot;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

/// <summary>A read-only series. Null observations break the line, even in a miniature chart.</summary>
public partial class AnalyticsChart : Control
{
    private IReadOnlyList<AnalyticsPoint> _points = [];
    private Color _color;
    private string _unit = "";
    private bool _small;
    private int _selected;
    internal int CursorIndex
    {
        get => _selected;
        set { _selected = Math.Clamp(value, 0, Math.Max(0, _points.Count - 1)); QueueRedraw(); }
    }
    private int _fontSize;
    private static readonly Color Ink = new("ecf5ff"), Muted = new("aec8df");

    internal AnalyticsChart Configure(IReadOnlyList<AnalyticsPoint> points, string unit, string color, int size, bool small = false)
    {
        // Miniatures have no axis. Fit the observed span but keep all internal gaps.
        _points = small ? points.SkipWhile(p => p.Value == null).Reverse()
            .SkipWhile(p => p.Value == null).Reverse().ToArray() : points;
        _unit = unit;
        _color = new Color(color);
        _small = small;
        _fontSize = size;
        _selected = Math.Max(0, points.ToList().FindLastIndex(p => p.Value.HasValue));
        FocusMode = small ? FocusModeEnum.None : FocusModeEnum.All;
        MouseFilter = small ? MouseFilterEnum.Ignore : MouseFilterEnum.Pass;
        CustomMinimumSize = small ? new Vector2(48, 24) : new Vector2(0, 144 + size * 2);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
        return this;
    }

    private float Left => _small ? 1 : _fontSize * 6;
    private float Width => Math.Max(1, Size.X - Left - (_small ? 1 : 15));
    private int Index(float x) => Math.Clamp(Mathf.RoundToInt((x - Left) / Width * (_points.Count - 1)), 0, _points.Count - 1);
    private string Value(double? value, bool compact = false)
    {
        if (value is not { } v) return "No observation";
        var magnitude = Math.Abs(v);
        string number = compact && magnitude >= 1000 ? magnitude >= 1000000 ?
            (magnitude / 1000000).ToString("0.#", CultureInfo.InvariantCulture) + "M" :
            (magnitude / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k"
            : magnitude.ToString(_unit == "$" ? "N2" : "0.##", CultureInfo.InvariantCulture);
        return (v < 0 ? "−" : "") + (_unit == "$" ? "$" + number : number + _unit);
    }

    private string Readout(int index) => _points[index].Label + "   " + Value(_points[index].Value);
    public override string _GetTooltip(Vector2 atPosition) => _small || _points.Count == 0 ? "" : Readout(Index(atPosition.X));

    public override void _GuiInput(InputEvent input)
    {
        if (_points.Count == 0 || _small) return;
        if (input is InputEventMouseMotion m) _selected = Index(m.Position.X);
        else if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        { GrabFocus(); _selected = Index(click.Position.X); AcceptEvent(); }
        else if (input is InputEventKey { Pressed: true } key && key.Keycode is Key.Left or Key.Right or Key.Home or Key.End)
        {
            _selected = key.Keycode switch
            {
                Key.Home => 0, Key.End => _points.Count - 1,
                _ => Math.Clamp(_selected + (key.Keycode == Key.Left ? -1 : 1), 0, _points.Count - 1)
            };
            AcceptEvent();
        }
        else return;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = GetThemeFont("font", "Label");
        void LabelAt(float x, float y, string value, float width, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
            => DrawString(font, new(x,y), value, align, width, _fontSize, color);
        var values = _points.Where(p => p.Value.HasValue).Select(p => p.Value!.Value).ToArray();
        if (values.Length == 0)
        {
            if (!_small) LabelAt(0, Size.Y / 2, "No observations in this period", Size.X, Muted, HorizontalAlignment.Center);
            return;
        }
        double low = Math.Min(0, values.Min()), high = Math.Max(0, values.Max());
        if (low == high) high = 1;
        float top = _small ? 3 : 15, bottom = Size.Y - (_small ? 3 : 2 * _fontSize + 26);
        float X(int index) => Left + Width * index / Math.Max(1, _points.Count - 1);
        float Y(double value) => bottom - (float)((value - low) / (high - low)) * (bottom - top);
        if (!_small)
        {
            if (HasFocus()) DrawRect(new Rect2(Vector2.Zero,Size), new Color("ffc667"), false, 2);
            foreach (double value in new[] { low, high, low < 0 && high > 0 ? 0 : (low + high) / 2 })
            {
                DrawLine(new(Left,Y(value)), new(Left+Width,Y(value)), new Color(value == 0 ? "6583a0" : "294563"));
                LabelAt(1, Y(value) + 5, Value(value, true), Left-8, Muted, HorizontalAlignment.Right);
            }
            LabelAt(Left,bottom+_fontSize+5,_points[0].Label,Width/2,Muted);
            LabelAt(Left+Width/2,bottom+_fontSize+5,_points[^1].Label,Width/2,Muted,HorizontalAlignment.Right);
            DrawLine(new(X(_selected),top), new(X(_selected),bottom), new Color(_color,.52f));
            var readout = Readout(_selected);
            var prompt = "←   Explore   →";
            float Measure(string text) => font.GetStringSize(text, HorizontalAlignment.Left, -1, _fontSize).X;
            if (Measure(readout) + Measure(prompt) + 32 > Size.X) prompt = "← →";
            float promptWidth = Measure(prompt) + 8;
            LabelAt(8,Size.Y-7,readout,Size.X-promptWidth-16,Ink);
            LabelAt(Size.X-promptWidth-8,Size.Y-7,prompt,promptWidth,Muted,HorizontalAlignment.Right);
        }
        Vector2? prior = null;
        for (int i=0; i<_points.Count; i++)
        {
            if (_points[i].Value is not { } value) { prior = null; continue; }
            var p = new Vector2(X(i), Y(value));
            if (prior is { } last)
            {
                if (!_small && last.Y < bottom && p.Y < bottom && last.X < p.X)
                    DrawColoredPolygon([last,p,new(p.X,bottom),new(last.X,bottom)],new Color(_color,.09f));
                DrawLine(last,p,_color,2);
            }
            float radius = _small ? 1 : i == _selected ? 5 : 2.5f;
            DrawRect(new Rect2(p - new Vector2(radius,radius),new Vector2(2*radius,2*radius)), i == _selected && !_small ? Ink : _color);
            prior = p;
        }
    }
}
