using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal const string SceneryRoot = "res://Assets/Scenery/";
    // Native plate coordinates from tools/scenery/vegas-scale.cjs.
    // Reserve an extra foreground span south of the hotel plate. The
    // resort coordinates, aspect and native texel pitch remain unchanged.
    internal const int WelcomeSpan = 128, StripEdge = 32, StripPlateWidth = 2560+2*StripEdge,
        StripWidth = StripPlateWidth-2*StripEdge+WelcomeSpan,
        LuxorX = 237, GuitarX = 1523,
        SphereX = 1843, TrumpX = 2042, ResortsX = 2187, FontainebleauX = 2357, StratX = 2559;
    internal SceneryCatalog Backgrounds { get; private set; } = null!;
    internal SceneryProfile? ActiveProfile { get; private set; }
    internal SceneryFrame CurrentSky { get; private set; }
    internal bool SceneryEffectsDisabled, SceneryHidden;
    internal ColorRect Backdrop { get; private set; } = null!;
    internal float SceneryGround => Origin.Y;
    internal bool SceneryReady => _environment != null && _platesReady;
    private ShaderMaterial? _environment;
    private bool _platesReady;
    private (string Location, string Site, long Time, Vector2 Size, Vector2 Pan, float Zoom,
        PlayerPrefs Prefs, bool Static, bool Hidden, Vector2 Margins)? _projection;

    internal void CreateScenery(Control stage)
    {
        Backgrounds = SceneryCatalog.Load();
        Backdrop = new ColorRect
        {
            Name = "DistrictScenery", Color = new Color("81aac7"),
            MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None,
            TextureFilter = TextureFilterEnum.Nearest
        };
        stage.AddChild(Backdrop);
        Backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (GD.Load<Shader>(SceneryRoot + "district.gdshader") is { } shader &&
            Plate("ambient",1024,256) is { } sprites)
        {
            _environment = new ShaderMaterial { Shader = shader };
            _environment.SetShaderParameter("sprites",sprites);
        }
    }

    private static Texture2D? Plate(string name,int w = 2560,int h = 1032)
    {
        string path = SceneryRoot + name + ".png";
        if (!ResourceLoader.Exists(path)) return null;
        var texture = GD.Load<Texture2D>(path);
        return texture?.GetWidth() == w && texture.GetHeight() == h ? texture : null;
    }

    // Only the active pair is referenced by the material. The tutorial uses the inland city palette.
    private void SelectScenery(SceneryProfile profile)
    {
        ActiveProfile = profile;
        _platesReady = false;
        if (_environment == null) return;
        int width = profile.Id=="las-vegas" ? StripPlateWidth : 2560;
        var art = Plate(profile.Id,width,1032+profile.Headroom);
        var mask = Plate(profile.Id + "-lights",width,1032+profile.Headroom);
        _environment.SetShaderParameter("golden_gate",profile.Id=="san-francisco");
        _environment.SetShaderParameter("luxor_tip",profile.Id=="las-vegas" ? new Vector2(LuxorX,215) : Vector2.Zero);
        _environment.SetShaderParameter("strip_displays",new Vector2(SphereX,ResortsX));
        _environment.SetShaderParameter("plates",art == null ? default(Variant) : art);
        _environment.SetShaderParameter("emission_map",mask == null ? default(Variant) : mask);
        var globe = profile.Id=="las-vegas" ? Plate("sphere-earth",512,256) : null;
        _environment.SetShaderParameter("sphere_earth",globe == null ? default(Variant) : globe);
        var reel = profile.Id=="las-vegas" ? Plate("resorts-world",2420,1620) : null;
        _environment.SetShaderParameter("resorts_reel",reel == null ? default(Variant) : reel);
        var sign = profile.Id=="las-vegas" ? Plate("vegas-sign",1536,1760) : null;
        _environment.SetShaderParameter("vegas_sign",sign == null ? default(Variant) : sign);
        _platesReady = art != null && mask != null && (profile.Id!="las-vegas" || (globe!=null && reel!=null && sign!=null));
        Backdrop.Material = _platesReady ? _environment : null;
        if (!_platesReady) GD.PushWarning("Using sky colour only. Missing district artwork for " + profile.Id);
    }

    // Lightime changes one band every 15 minutes. Its last display, red at
    // 06:00, stays on for one minute before the spire goes dark for the day.
    internal static float PlazaQuarter(long seconds)
    {
        long local = seconds % 86400;
        return local is >= 21660 and < 64800 ? 24 : local / 900 % 24;
    }

    // Four ten-minute programmes. Integer reduction keeps the loop stable
    // over long saves and through midnight. The still mode uses the atlas.
    internal static float SphereShow(long seconds, bool motion) =>
        motion ? (seconds % 2400 + 120) % 2400 / 600f : -1f;

    // Three 10-minute shows. Both signs and the reflection share a frame.
    internal static int ResortsFrame(long seconds, bool motion) =>
        motion ? (int)(seconds % 1800 / 5) : 0;

    // Each act spans ten game minutes. Reduce the long clock before
    // conversion so a saved tower keeps accurate timing over many years.
    internal static float GuitarShow(long seconds, bool motion) =>
        motion ? seconds % 1800 / 600f : -1f;

    // One ten-minute chase, recorded at twelve frames per real second at 1x.
    // The negative frame selects steady lamps, independent of pausing the game.
    internal static int VegasSignFrame(long seconds, bool motion) =>
        motion ? (int)(seconds % 600 / 5) : -1;

    internal void SynchronizeScenery()
    {
        var game = OwnerGame.Session;
        if (game == null || Backdrop == null) return;
        var prefs = OwnerGame.EnvironmentPreferences;
        var margins = game.LocationId == "las-vegas" ? new Vector2(RailLeft,Size.X-RailRight) : Vector2.Zero;
        var state = (game.LocationId,game.SiteId,game.Tick,Size,_pan,Zoom,prefs,SceneryEffectsDisabled,SceneryHidden,margins);
        if (_projection == state) return;
        _projection = state;
        var id = game.LocationId == "civic-center" ? "beijing" : game.LocationId;
        if (ActiveProfile?.Id != id)
            SelectScenery(Backgrounds.Profiles.FirstOrDefault(x => x.Id == id) ?? Backgrounds.Profiles[0]);
        var p = ActiveProfile!;
        int seed = SceneryCatalog.Seed(p,game.SiteId);
        bool movement = prefs.AmbientAnimation && !prefs.ReducedMotion && !SceneryEffectsDisabled;
        bool parallax = prefs.BackgroundParallax && !prefs.ReducedMotion && !SceneryEffectsDisabled;
        var sky = Backgrounds.Sample(p,seed,game.Tick + game.ClockOriginSeconds,
            movement,prefs.DecorativeWeather && !SceneryEffectsDisabled);
        CurrentSky = sky;
        Backdrop.Visible = Origin.Y > 0 && !SceneryHidden;
        Backdrop.Color = SceneryReady ? Colors.White : sky.Horizon;
        if (!SceneryReady || !Backdrop.Visible) return;
        // Project independent planes from the real world ground. Keep a single art aspect
        // ratio at every zoom and convert the pan to authoring pixels before parallax.
        float scale = Math.Clamp(2 * Mathf.Sqrt(Zoom / .82f),1.4f,2.4f);
        // Keep tall antennas and bridge towers inside the normal street view. A tighter
        // zoom can crop the skyline, and panning up still moves it out of the frame.
        float fit = FrameHeight * .755f / p.FramingHeight;
        scale = Math.Min(scale,fit * Mathf.Max(1,Mathf.Sqrt(Zoom / 1.15f)));
        float focus = Mathf.Clamp(Size.X * .28f / scale - 235,-18,88);
        // Center the full Golden Gate crossing between its two anchorages.
        // The tower and HUD keep their normal camera positions.
        if (p.Id == "san-francisco" && p.Bridge is [var north,var south,_])
            focus = (north + south) * .5f - 1280;
        float dx = parallax ? _pan.X / Zoom * .49f : 0;
        // Street view starts at the welcome sign and follows the parcel north.
        // Leave the native texel grid intact at normal zoom. At overview zoom
        // fit the entire panorama, even with camera parallax switched off.
        if (p.Id == "las-vegas")
        {
            float width = Math.Max(1,Size.X - margins.X - margins.Y);
            float fitStrip = width / StripWidth;
            float street = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.76f,Zoom));
            float target = Mathf.Lerp(fitStrip,Math.Max(1,fitStrip),street);
            scale = Math.Min(scale,target * Mathf.Max(1,Mathf.Sqrt(Zoom / 1.15f)));
            float left = parallax && p.DepthX[2]>0 ? Math.Max(0,(StripWidth - width / scale) * .5f) : 0;
            focus = (margins.Y - margins.X) * .5f / scale - left - WelcomeSpan * .5f;
            // Map the first and last buildable spans to the ends of the Strip.
            // Limit overscroll to the plain scenery beyond the sign and the STRAT.
            float travel = Math.Max(1,OwnerGame.World.SiteWidth - ConstructionWorld.LegacyWidth) * Bay * Zoom;
            dx = left>0 ? -Mathf.Clamp(-_pan.X / travel,0,1) * 2 * left / p.DepthX[2] : 0;
        }
        float dy = parallax ? Mathf.Clamp(_pan.Y / scale,-45,72) : 0;
        Vector4 Layer(float[] v) => new(v[0],v[1],v[2],v[3]);
        var material = _environment!;
        material.SetShaderParameter("layout_px",new Vector4(Size.X,Size.Y,Origin.Y,scale));
        material.SetShaderParameter("shift_x",Layer(p.DepthX)*dx - Vector4.One*focus);
        material.SetShaderParameter("shift_y",(Vector4.One-Layer(p.DepthY))*dy);
        material.SetShaderParameter("sky_top",sky.Top);
        material.SetShaderParameter("sky_bottom",sky.Horizon);
        material.SetShaderParameter("cloud_tint",sky.Clouds);
        material.SetShaderParameter("water_tint",sky.Water);
        material.SetShaderParameter("lighting",sky.Light);
        material.SetShaderParameter("celestial",sky.Celestial);
        material.SetShaderParameter("atmosphere",sky.Atmosphere);
        material.SetShaderParameter("weather",sky.Climate);
        material.SetShaderParameter("travel",sky.Drift);
        material.SetShaderParameter("phase",sky.Phase);
        material.SetShaderParameter("region",new Vector4(p.Water,p.Clouds,p.Lights,p.Traffic));
        material.SetShaderParameter("flora",new Vector4(p.Trees,p.Palms ? 1 : 0,p.Birds ? 1 : 0,p.Heat ? 1 : 0));
        material.SetShaderParameter("quality",SceneryEffectsDisabled ? 0 : prefs.BackgroundQuality);
        material.SetShaderParameter("moving",movement);
        material.SetShaderParameter("bridge",p.Bridge is [var first, var end, var y] ? new Vector3(first,end,y) : Vector3.Zero);
        material.SetShaderParameter("fleet",new Vector3(p.Fleet,p.KeepLeft ? 1 : 0,p.Crossing));
        material.SetShaderParameter("plaza_quarter",p.Id=="hong-kong" ? PlazaQuarter(game.Tick+game.ClockOriginSeconds) : -1f);
        material.SetShaderParameter("sphere_show",p.Id=="las-vegas" ? SphereShow(game.Tick+game.ClockOriginSeconds,movement) : -1f);
        material.SetShaderParameter("resorts_frame",p.Id=="las-vegas" ? ResortsFrame(game.Tick+game.ClockOriginSeconds,movement) : -1);
        material.SetShaderParameter("sign_frame",p.Id=="las-vegas" ? VegasSignFrame(game.Tick+game.ClockOriginSeconds,movement) : -1);
        material.SetShaderParameter("guitar",p.Id=="las-vegas"
            ? new Vector3(GuitarX,122,GuitarShow(game.Tick+game.ClockOriginSeconds,movement)) : Vector3.Zero);
        material.SetShaderParameter("noise_key",(float)(seed % 541));
    }

    private static void PaintPalm(PixelArt p)
    {
        for (int y = 16; y < 59; y++)
        {
            int x = 18 + (y - 16) / 8;
            p.R(x, y, 4, 1, y % 5 == 0 ? "9b9172" : "796f58"); p.R(x, y, 1, 1, "b5a17b");
        }
        foreach (var (end, drop) in new[] { (1, 11), (4, 1), (12, -9), (24, -10), (40, -2), (43, 9), (34, 15) })
        {
            for (int i = 0; i <= 16; i++)
            {
                double f = i / 16d;
                int x = (int)Math.Round(19 + (end - 19) * f);
                int y = 16 + (int)Math.Round(drop * f - 7 * Math.Sin(f * Math.PI));
                p.R(x, y, 2, 2, "759176");
                if (i > 3 && i < 15) p.R(x, y + 2, 1, Math.Min(5, (16 - i) / 2 + 1), "537d68");
            }
        }
        p.R(7, 57, 31, 2, "84917b"); p.R(5, 59, 34, 1, "bab496");
    }
}
