using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Render one batch of the actual gameplay layers per phase. This is only
    // requested by the art capture tool, never during a normal session.
    private async Task SaveSubwayFilm(string[] cities)
    {
        const int w = SubwayArt.Width, h = SubwayArt.Height;
        var sheet = new SubViewport
        {
            Size = new(w * 2, h * 5), Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
        };
        AddChild(sheet);
        int phase = 0;
        var surface = new Node2D { TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        sheet.AddChild(surface);
        var path = ProjectSettings.GlobalizePath("res://artifacts/metro-frames/");
        foreach (var city in cities) System.IO.Directory.CreateDirectory(path + city);
        surface.Draw += () =>
        {
            for (int i = 0; i < cities.Length; i++)
            {
                var origin = new Vector2(i % 2 * w, i / 2 * h);
                surface.DrawTexture(SubwayArt.Preview(cities[i]), origin);
                SubwayArt.Animate(surface, origin, cities[i], phase, (int)SubwayPeriod.RushHour, false, Colors.White);
            }
        };
        try
        {
            for (int f = 0; f < 100; f++)
            {
                phase = f * SubwayArt.Cycle / 100;
                surface.QueueRedraw();
                sheet.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = sheet.GetTexture().GetImage();
                for (int i = 0; i < cities.Length; i++)
                {
                    using var frame = image.GetRegion(new Rect2I(i % 2 * w, i / 2 * h, w, h));
                    string file = $"{path}{cities[i]}/{f:D3}.png";
                    if (frame.SavePng(file) != Error.Ok) throw new System.IO.IOException(file);
                }
            }
        }
        finally { sheet.QueueFree(); }
    }

    // Draw the same station layers as gameplay at integer zoom. Fixed phases
    // let the documentation compare cities without advancing a live session.
    private async Task SaveSubwayGallery()
    {
        var cities = _locations.Locations.Where(city => city.HasOperatingSubway).ToArray();
        if (cities.Length != 10 || cities.Any(city => !SubwayArt.HasStation(city.Id)))
            throw new InvalidOperationException("The subway gallery is missing a city.");

        await Render("subway-tokyo.png", true);
        await Render("subway-gallery.png", false);
        if (OS.GetCmdlineUserArgs().Contains("--subway-film"))
            await SaveSubwayFilm(cities.Select(c => c.Id).ToArray());

        async Task Render(string file, bool tokyo)
        {
            const int margin=24, gap=16, top=82, heading=42;
            int columns=tokyo ? 1 : 2;
            int[] hours = [1, 6, 15, 12, 8, 18];
            int count=tokyo ? hours.Length : cities.Length;
            var rule = _rules.For("subway")!;
            int scale=tokyo ? 2 : 1;
            int artWidth=SubwayArt.Width*scale, artHeight=SubwayArt.Height*scale;
            int width=margin*2+columns*(artWidth+gap)-gap;
            int height=top+count/columns*(heading+artHeight+gap)-gap+margin;
            var sheet = new SubViewport
            {
                Size=new(width,height), Disable3D=true,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled
            };
            AddChild(sheet);
            try
            {
                var banner = new Node2D { TextureFilter=CanvasItem.TextureFilterEnum.Nearest };
                banner.Draw += () =>
                {
                    banner.DrawRect(new Rect2(0,0,width,height),new Color("081422"));
                    banner.DrawString(PixelHeading, new(margin,51), tokyo ? "TOKYO   /   GINZA LINE" : "SUBWAY STATIONS",
                        HorizontalAlignment.Left, width-2*margin, 51, new Color("fff5df"));
                    banner.DrawString(PixelHeading, new(margin,47), "VERTICAL DISTRICT",
                        HorizontalAlignment.Right, width-2*margin, 36, new Color("75deef"));
                    banner.DrawRect(new Rect2(margin,65,width-2*margin,2),new Color("35536c"));
                };
                sheet.AddChild(banner);
                for (int i=0;i<count;i++)
                {
                    string city = tokyo ? "tokyo" : cities[i].Id;
                    int x=margin+i%columns*(artWidth+gap);
                    int y=top+i/columns*(heading+artHeight+gap);
                    int hour = tokyo ? hours[i] : 15;
                    var period = SubwayDemand.Period(rule, hour);
                    bool packed = tokyo && i == hours.Length - 1;
                    int busy = packed ? 5 : (int)period;
                    // Offset the walkers between platforms so station names
                    // stay clear while the train is stopped with doors open.
                    int boarding=49+i;
                    int phase=tokyo ? 60 : boarding;
                    string title=tokyo ? $"{hour:00}:00  /  {SubwayPeriodName(period)}"
                        : $"{cities[i].Name}  /  {SubwayArt.StationName(city)}";
                    string label=tokyo ? busy==0 ? "After hours" : packed ? "Full station  /  1,300 people"
                        : $"Base demand  /  {SubwayDemand.BaseVisitorsPerTrain(rule, hour)} visitors per train"
                        : SubwayArt.LineName(city);
                    Color stripe=new(SubwayArt.LineColor(city));
                    Color tint=Colors.White;
                    var header = new Node2D { Position=new(x,y), TextureFilter=CanvasItem.TextureFilterEnum.Nearest };
                    header.Draw += () =>
                    {
                        header.DrawRect(new Rect2(0,0,artWidth,heading),new Color("182e46"));
                        header.DrawRect(new Rect2(0,0,7,heading),stripe);
                        header.DrawString(PixelHeading,new(19,30),title,HorizontalAlignment.Left,
                            artWidth-36,34,Colors.White);
                        header.DrawString(PixelHeading,new(19,29),label,HorizontalAlignment.Right,
                            artWidth-36,28,new Color("bdd8eb"));
                    };
                    sheet.AddChild(header);

                    // Clip each platform independently as the consist is wider
                    // than the station opening.
                    var clip = new Control
                    {
                        Position=new(x,y+heading), Size=new(artWidth,artHeight),
                        ClipContents=true, MouseFilter=Control.MouseFilterEnum.Ignore
                    };
                    sheet.AddChild(clip);
                    var surface = new Node2D { Scale=new(scale,scale), TextureFilter=CanvasItem.TextureFilterEnum.Nearest };
                    surface.Draw += () =>
                    {
                        var origin=Vector2.Zero;
                        surface.DrawTexture(busy==0 ? SubwayArt.Closed(city) : SubwayArt.Preview(city),origin,tint);
                        SubwayArt.Animate(surface,origin,city,phase,busy,false,tint);
                    };
                    clip.AddChild(surface);
                }
                sheet.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=sheet.GetTexture().GetImage();
                if (image.SavePng("res://artifacts/"+file)!=Error.Ok)
                    throw new System.IO.IOException("Could not save " + file);
            }
            finally { sheet.QueueFree(); }
        }
    }
}
