using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Draw the same station layers as gameplay at integer zoom. Fixed phases
    // let the documentation compare cities without advancing a live session.
    private async Task SaveSubwayGallery()
    {
        var cities = _locations.Locations.Where(city => city.HasOperatingSubway).ToArray();
        if (cities.Length != 10 || cities.Any(city => !SubwayArt.HasStation(city.Id)))
            throw new InvalidOperationException("The subway gallery is missing a city.");

        await Render("subway-tokyo.png", true);
        await Render("subway-gallery.png", false);

        async Task Render(string file, bool tokyo)
        {
            const int margin=24, gap=16, top=82, heading=42;
            int columns=tokyo ? 1 : 2;
            int count=tokyo ? 4 : cities.Length;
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
                    int busy=tokyo ? i : 2;
                    // Offset the walkers between platforms so station names
                    // stay clear while the train is stopped with doors open.
                    int boarding=i%2==0 ? 12+i*2 : 89+i;
                    int phase=tokyo ? i switch { 0 or 1 => 360, 2 => 130, _ => 60 } : boarding;
                    string title=tokyo ? i switch { 0 => "Closed", 1 => "Quiet", 2 => "Regular service", _ => "Rush hour" }
                        : cities[i].Name;
                    string label=tokyo ? i switch { 0 => "After hours", 1 => "Between trains", 2 => "Ready to depart", _ => "Boarding" }
                        : SubwayArt.LineName(city);
                    Color stripe=new(SubwayArt.LineColor(city));
                    Color tint=busy==0 ? SubwayArt.Night : Colors.White;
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
                        surface.DrawTexture(SubwayArt.Preview(city),origin,tint);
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
