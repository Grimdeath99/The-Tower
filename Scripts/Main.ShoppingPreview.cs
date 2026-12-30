using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // --construction-smoke --shop-motion-capture. Keep the simulation on the
    // first arrivals, a full showroom and the first busy checkout line.
    private async Task CaptureShoppingPreview()
    {
        const int fps = 12, light = 4 * fps, checkout = 7 * fps, frames = 10 * fps;
        SetProcess(false);
        Canvas.SetProcess(false);
        string folder = ProjectSettings.GlobalizePath("res://.build/sports-art/preview");
        Directory.CreateDirectory(folder);

        foreach (var (type, _, _, _, places, start) in StoreScenarios)
        {
            long store = SetupShopArrivals(type, start);
            Session.Advance(60);
            for (int i = 0; i < 500 && Session.Occupancy(store) < ShopLiftSize; i++) Session.Step();

            ResetSessionView();
            Canvas.ChangeZoom(2.4f / Canvas.Zoom);
            Canvas.QueueRedraw();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var view = Session.PresentationFor(store);
            int shoppers = view.VisitorsInside + view.OutsideQueue;
            int browsing = view.Occupants.Count(person => person.Activity == PersonActivity.Visiting);
            GD.Print($"SHOP_MOTION_SAMPLE {type} {Session.ClockText} {shoppers} shoppers, {browsing} browsing, " +
                $"{view.Workload} at checkout, {view.OutsideQueue} waiting.");
            if (shoppers < ShopLiftSize || shoppers >= places || shoppers != Session.Occupancy(store)
                || type != "shop" && browsing == 0 || view.SpriteState is RoomVisualState.Construction or RoomVisualState.Closed)
                throw new InvalidOperationException($"Missing first shopping group in {type}.");

            var viewport = new SubViewport
            {
                Size = (Vector2I)Canvas.RoomArtwork(view).GetSize() * 3, Disable3D = true,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
            };
            AddChild(viewport);
            try
            {
                var panel = new Control { Size = viewport.Size, TextureFilter = TextureFilterEnum.Nearest };
                int drawn = 0;
                panel.Draw += () => drawn = Canvas.DrawRoomPortrait(panel, view);
                viewport.AddChild(panel);
                long tick = Session.Tick;
                for (int i = 0; i < frames; i++)
                {
                    if (i == light)
                    {
                        if (Session.Tick != tick) throw new InvalidOperationException("The capture advanced the simulation.");
                        for (int step = 0; step < 500 && Session.Occupancy(store) < places; step++) Session.Step();
                        view = Session.PresentationFor(store);
                        if (view.VisitorsInside + view.OutsideQueue != places) throw new InvalidOperationException(type + " not full.");
                        tick = Session.Tick;
                    }
                    if (i == checkout)
                    {
                        if (Session.Tick != tick) throw new InvalidOperationException("The capture advanced the simulation.");
                        int tills = Catalog.Get(type).Operations.StaffRequired;
                        for (int step = 0; step < 300 && (view.Workload < tills || view.OutsideQueue == 0); step++)
                        {
                            Session.Step();
                            view = Session.PresentationFor(store);
                        }
                        if (view.Workload != tills || view.OutsideQueue == 0 || TowerCanvas.OpenRegisters(view) != tills)
                            throw new InvalidOperationException(type + " missing a staffed checkout.");
                        GD.Print($"SHOP_CHECKOUT_SAMPLE {type} {view.VisitorsInside + view.OutsideQueue} shoppers, {tills} cashiers.");
                        tick = Session.Tick;
                    }
                    Canvas.SampleRoomClock(i / (double)fps + .001);
                    drawn = 0;
                    panel.QueueRedraw();
                    viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    if (drawn != Session.Occupancy(store))
                        throw new InvalidOperationException($"{type} frame {i} drew {drawn} of {Session.Occupancy(store)} shoppers.");
                    using var image = viewport.GetTexture().GetImage();
                    if (image.SavePng(Path.Combine(folder, $"{type}-{i}.png")) != Error.Ok)
                        throw new IOException($"Could not capture {type} frame {i}.");
                }
                if (Session.Tick != tick) throw new InvalidOperationException("The capture advanced the simulation.");
            }
            finally
            {
                viewport.QueueFree();
            }
        }
        GD.Print($"SHOP_MOTION_CAPTURE_PASS: {StoreScenarios.Length} shops, {frames} frames each at {fps} fps.");
    }
}
