using Godot;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyWideSite()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Wide site: " + detail);
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/wide-{name}.png") == Error.Ok, "Capture failed " + name);
        }
        async Task Drag(int start, int end, int level, int added, string? shot = null)
        {
            var before = Session.Serialize();
            await PointerMove(start, level);
            await PointerButton(start, level, true);
            await PointerMove(end, level);
            Check(Canvas.HasFloorDrag, $"Could not grab {start}/{level}.");
            int quoted = IsLobbyTool ? Canvas.CurrentLobbyProposal().NewCount : Canvas.CurrentFloorProposal().NewCount;
            Check(quoted == added && Session.Serialize() == before, $"Preview expected {added}, got {quoted}.");
            if (shot != null) await Capture(shot);
            await PointerButton(end, level, false);
        }

        // Recreate the exact omission used by older sessions with the original 32-bay
        // unmasked purchases. Independent persistence tests load shipped legacy files.
        var originalSites = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/locations.json"))!;
        originalSites["buildableBays"] = ConstructionWorld.LegacyWidth;
        var old = OfficeCommuteScenario.Create(Catalog, _rules, LocationCatalog.Load(originalSites.ToJsonString()),
            officeCount: 1, elevatorCapacity: 2);
        Check(old.World.SiteWidth == 32, "Expected a 32-bay source tower.");
        static bool SameState(GameSession original, GameSession migrated)
        {
            var state = JsonNode.Parse(original.Serialize())!;
            state["world"]!["siteWidth"] = 256;
            return JsonNode.DeepEquals(state, JsonNode.Parse(migrated.Serialize()));
        }
        for (int i = 0; i < 1800 && !old.Transport.Journeys.Any(j => j.State == JourneyState.Riding); i++) old.Step();
        Check(old.Transport.Journeys.Any(j => j.State == JourneyState.Riding), "Missing populated commute.");
        var saved = old.Serialize();
        var legacy = JsonNode.Parse(saved)!.AsObject();
        legacy["world"]!.AsObject().Remove("siteWidth");
        var restored = GameSession.Deserialize(Catalog, _rules, _locations, legacy.ToJsonString());
        Check(SameState(old, restored) && !restored.World.HasFloor(1, ConstructionWorld.LegacyWidth),
            "An old commute, financial history or original slab changed.");
        old.Advance(300);
        restored.Advance(300);
        Check(SameState(old, restored), "Old commute diverged after loading.");
        GD.Print("WIDE_MIGRATION_PASS H: paid bays, finances, passengers and resumed commute.");

        foreach (var height in new[] { 2, 3 })
        {
            StartSite(false);
            FramePlacement(247, 1);
            ChooseLobbyHeight(height);
            await Layout();
            await Drag(246, 254, 0, 9);
            await Drag(254, 255, 0, 1);
            var hall = RoomAt(255, height - 1);
            Check(hall?.LobbyWidth == 10 && hall.LobbyHeight == height && !World.HasFloor(1, 255)
                && !Session.QuoteFloorSpan(1, 255, 256).Check.Success, "Tall lobby void changed.");
            SetTool("floor");
            await Drag(255, 246, height, 10);
            Check(World.Covers(height, 246, 256) && !World.HasFloor(height, 245), "Ceiling support at edge.");
        }

        StartDistrict(new(Sandbox: true));
        Check(World.SiteWidth == 256 && ConstructionWorld.MinFloor == -10 && ConstructionWorld.MaxFloor == 249 &&
            World.Floors.SequenceEqual(new[] { 0 }) && World.Rooms.Count == 0, "Plot bounds or starter land.");
        SetTool("floor");
        Check(!PreviewAt(246, 1).Success, "Missing street entrance accepted.");
        ChooseLobbyHeight(1);
        FramePlacement(32, 1);
        await Layout();
        await Drag(26, 31, 0, 6);
        var lobby = RoomAt(26, 0)!;
        await Drag(30, 42, 0, 11, "lobby");
        Check(RoomAt(42, 0)?.Id == lobby.Id && RoomAt(26, 0)?.LobbyWidth == 17, "Extension replaced the entrance.");
        SetTool("floor");
        await Drag(26, 31, 1, 6);
        await Drag(29, 42, 1, 11, "floor");
        Check(World.Covers(1, 26, 43) && !World.HasFloor(1, 43) && !PreviewAt(43, 2).Success, "Support leaked.");
        FramePlacement(0, 0);
        await Layout();
        Check(Canvas.Cell(Canvas.CellCenter(-1, 0)).X == -1 && Canvas.Cell(Canvas.GridCorner(0, 0)).X == 0
            && !PreviewAt(-1, 1).Success && PreviewAt(0, 1).Success, "West edge snapping.");
        await PointerClick(0, 1);
        Check(World.HasFloor(1, 0) && !World.HasFloor(1, 1), "West edge commit.");
        GD.Print("WIDE_STRUCTURE_PASS A,B: 256 bays, unchanged B10/249 limits, all lobby heights and floor support.");

        Canvas.ChangeZoom(1.25f);
        FramePlacement(246, 1);
        await Layout();
        Check(!PreviewAt(256, 1).Success && Canvas.Cell(Canvas.GridCorner(256, 0)).X == 256 &&
            Canvas.Cell(Canvas.CellCenter(255, 1)) == (255, 1), "East edge snapping.");
        await Drag(238, 255, 1, 18);
        await Drag(255, 238, 2, 18);
        Check(!World.HasFloor(1, 237) && World.Covers(2, 238, 256) &&
            !Session.Transport.CanReach(1, 42, 1, 238), "New upper wings joined without a route.");
        SetTool("elevator");
        await PointerDrag(247, 0, 247, 1);
        Check(ElevatorAt(247, 1) != null && Session.Transport.CanReach(0, 26, 1, 255), "No public elevator route.");
        SetTool("extend-elevator");
        await PointerDrag(247, 1, 247, 2);
        Check(ElevatorAt(247, 2) != null, "Elevator extension failed.");
        SetTool("stair");
        await PointerClick(242, 1);
        SetTool("escalator");
        await PointerClick(251, 0);
        Check(ConnectionAt(242, 1) != null && ConnectionAt(251, 0) != null &&
            Session.Transport.CanReach(0, 26, 2, 255), "Stairs or escalator access.");
        SetTool("room", "atrium");
        Check(!PreviewAt(251, 1).Success, "Tall facility overran boundary.");
        await PointerClick(238, 1);
        Check(RoomAt(238, 2)?.DefinitionId == "atrium", "Missing high-bay atrium.");
        SetTool("room", "office");
        await PointerClick(250, 2);
        ShowSidebarHome(false);
        await Layout();
        await ClickPlacementControl(_sidebarChoices["Shops"].Row);
        await ClickPlacementControl(_roomList.GetNode<Button>("shop"));
        var cash = World.CashMinor;
        int lastStart = World.SiteWidth - Catalog.Get("shop").Width;
        Check(lastStart == 248, "Expected the convenience store to occupy the final eight bays.");
        await PointerMove(lastStart, 1);
        Check(PreviewAt(lastStart, 1).Success && !PreviewAt(lastStart + 1, 1).Success, "Shop edge validation.");
        await Capture("shop-preview");
        await PointerClick(lastStart + 1, 1);
        Check(World.CashMinor == cash, "Outside placement charged cash.");
        await PointerClick(lastStart, 1);
        var shop = RoomAt(255, 1)!;
        Check(shop.DefinitionId == "shop" && shop.X == lastStart && World.CashMinor == cash - Catalog.Get("shop").CostMinor,
            "Far shop purchase or identity.");
        SetTool("select");
        Canvas.ChangeZoom(1.4f, Canvas.CellCenter(255, 1));
        await PointerClick(255, 1);
        Check(SelectedId == shop.Id && Session.IsAccessible(shop.Id), "Inspecting the rightmost bay after zoom.");
        await Capture("district");
        Canvas.ChangeZoom(.01f);
        Check(Canvas.CellCenter(0, 0).X > _sidebarBuildTab.GetGlobalRect().End.X &&
            Canvas.CellCenter(255, 0).X < _propertyTabs[0].GetGlobalRect().Position.X, "Overview missed an edge.");
        await Capture("overview");
        GD.Print("WIDE_INPUT_PASS C,E,F,G: rightmost shop, inspection, camera, stairs, escalator, extended lift and gaps.");

        string path = System.IO.Path.Combine(_saveDirectory, "wide-site.json");
        var expected = Session.Serialize();
        Check(SaveTo(path), "Save failed.");
        string json = SaveFileStore.Load(path);
        for (int pass = 0; pass < 3; pass++)
        {
            Session = GameSession.Deserialize(Catalog, _rules, _locations, json);
            Check(Session.Serialize() == expected && World.SiteWidth == 256 && RoomAt(255, 1)?.Id == shop.Id &&
                Session.Transport.CanReach(0, 26, 2, 255), "Save drift on pass " + pass);
            json = Session.Serialize();
        }
        ResetSessionView();
        FramePlacement(247, 1);
        SetTool("demolish");
        await Layout();
        await PointerMove(255, 1);
        Check(Canvas.DemolitionHoverId == shop.Id, "Demolition hover missed the saved footprint.");
        await PointerClick(255, 1);
        Check(RoomAt(lastStart, 1) == null && World.HasFloor(1, 255) && ElevatorAt(247, 2) != null &&
            Session.ValidateRoom("shop", lastStart, 1).Success, "Demolition damaged floor or shaft.");
        GD.Print("WIDE_SITE_SMOKE_PASS D,I,J: repeated disk restore, same width and IDs, demolition and reusable footprint.");
    }
}
