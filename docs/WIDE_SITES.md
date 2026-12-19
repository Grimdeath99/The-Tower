# Building across 256 bays

Every standard location now has **256 buildable bays**. The first 32 remain in place. The other 224 start as vacant land on the right. You can still build 250 levels including G, plus B1 through B10, subject to your permits. You need a lobby on G before building any other floor, including a basement.

## Find the new land

With the selection tool active, roll the mouse wheel down or press **−** to zoom out. At overview scale a ruler shows bay numbers between the side panels. Bright blue marks show the frontage of ground rooms and the floor immediately above G. The ruler is a guide. Zoom in over a wing to inspect it, or drag the view left with the middle mouse button to travel right. **Home** returns to the starting view.

![Both ends of the site in one view with the new bay ruler below the street](wide-overview.png)

## Build past the old boundary

The bay numbers here match the game. Both endpoints of a drag count.

1. On an empty foundation, press **L**, select **1 Floor** and drag along **G** from bay **27** to **32**. Drag again from **31** to **43**. The existing entrance stays in place. You buy 11 more bays for $22,000. For taller lobbies, extend at the same height and build the first ordinary floor on 02 or 03.

   ![Street Lobby extension across bay 32](wide-lobby.png)

2. Press **F** and drag on **01** from **27** to **32**. Now drag from **30** to **43**. The overlap is free. The 11 new bays cost $1,718.75. Every bay above needs support. A floor that skips part of the site leaves a real gap.

   ![The supported floor extension, with existing and new coverage highlighted](wide-floor.png)

3. Pan to the right end. On **01** and then **02**, build bays **239–256**. Connect G to 01 with an elevator at **248** and extend it to 02. Enable new stops as needed. The test wing also has stairs at **243** from 01, an up escalator at **252** from G, a two-level atrium starting at **239** on 01 and an office starting at **251** on 02.

4. Select **Build → Shops → Convenience Store**. Preview the shop on **01** at **249**. Its eight bays end exactly at **256**. Starting at **250** would cross the edge, so the game rejects the placement without charging you.

   ![Valid eight-bay shop preview at the right boundary](wide-shop-preview.png)

5. Place the shop. Return to selection and click its last bay to inspect it. Use **Demolish** to remove the shop. The floor and elevator remain available.

   ![The completed Convenience Store at bay 256 with its inspector open](wide-district.png)

## Dimensions and saved towers

| Measurement | Before | Now |
|---|---:|---:|
| Buildable bays | 32 | 256 |
| Horizontal simulation coordinates | 0–31 | 0–255 |
| Width at 27 world pixels per bay | 864 px | 6,912 px |
| Storey height | 64 px | 64 px |
| Above ground, including G | 250 | 250 |
| Basement levels | 10 | 10 |
| Floor price per new bay | $156.25 | $156.25 |
| Cost across the entire standard site | $5,000 | $40,000 |

- `Data/locations.json` sets the shared `buildableBays` value for the 13 regional locations and Civic Center. An individual site object can override it with the same key. Supported values range from 32 to 4,096. Older catalogue files default to 256. `ConstructionWorld.SiteWidth` supplies the resolved width to placement, routing and the camera.
- Room, person and tile sizes are unchanged. The horizontal range is half-open `[0, SiteWidth)`. Keeping zero fixed preserves entrances, transit coordinates and site eligibility. The ground remains permanent. Upper floors, basements and lobby volumes are paid for separately. Scenarios keep their original 32-bay purchases and budgets.
- Existing saves inherit their configured site width on load. A saved `world.siteWidth` greater than the location setting wins. Loading never multiplies a dimension. The game reads the original file in memory and writes the new field on the next normal save through its existing backup process.
- An old floor purchase with no mask covers exactly bays 1–32. Explicit masks retain the original absolute bay positions. Arbitrary-precision integers preserve the high bits as exact decimal JSON numbers. Coverage uses one bitset per built level. Empty bays create no people, tenants, shops or routes. Construction previews use the existing topology cache.
- Camera movement, edge scrolling, pointer snapping and placement controls follow the resolved width. The view tiles ground and facade pieces and skips off-screen geometry. At 1,672 × 940, the 256-bay overview fits with both side panels open. Very wide custom sites or narrow views may require panning at minimum zoom.

## Verification

Run the following from the repository root with Godot 4.7.2 .NET and .NET SDK 10.0.301 targeting net8.0. The first command builds the solution, runs all seven suites, and tests the construction, title and settings scenes. The second runs the focused Godot checks using a console executable on PATH. To capture the five images, remove `--headless` and append `--management-captures` with the `artifacts` directory present.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
Godot_v4.7.2-stable_mono_win64_console.exe --headless --path . -- --construction-smoke --wide-site-smoke
```

All **380** suite cases passed. The focused checks passed in headless and rendered Godot. The Godot MCP playtest also opened the populated Main scene, paused and zoomed out to show the original tower against the 256-bay ruler.

| Check | Observed result |
|---|---|
| A–B | Confirmed 256 bays, G–249 and B1–B10. Extended a lobby and a floor across bay 32. Extended two- and three-storey lobbies at bay 256 and built on their ceilings. Interior voids stayed open. |
| C–D | Built a Convenience Store in 249–256 through the Shops menu. Inspected and demolished it through bay 256 after reload. The same footprint was reusable. |
| E | Built and extended an elevator, added stairs and an escalator, checked access from the lobby and verified that separated upper wings had no automatic path. |
| F–G | Accepted the first and last bays, rejected coordinates −1 and 256, and blocked overhanging room volumes. Panning, zooming and selecting with both panels open kept the pointer on the intended bay. |
| H | Loaded a populated 32-bay commute with a riding passenger and no width field. Compared the complete saved state except width immediately and after 300 further simulation steps. Persistence tests also exercised legacy saves and a 384-bay custom site. |
| I–J | Saved the far wing to disk and checked three deserialize and serialize cycles. Width, IDs, financial state, footprints and routes were stable. |

## Files changed for the wider site

Paths are relative to the project root. Script and test names below use the `.cs` extension unless shown otherwise.

| Directory | Files |
|---|---|
| Root and data | `README.md`, `Data/locations.json`, `tools/export-windows.ps1` |
| `src/VerticalDistrict.Core` | ConstructionWorld, ConstructionWorld.Floors, ConstructionWorld.Lobbies, ContentCatalog |
| Core geography and persistence | Geography/LocationCatalog, Persistence/ConstructionSnapshot, Persistence/ConstructionWorld.Persistence |
| Core simulation | GameSession, GameSession.Commands, GameSession.Inspection, GameSession.Persistence, MorningDistrictScenario, OfficeCommuteScenario, OperatingExampleScenario, TransferScenario |
| Core transport | TransportSystem, TransportPlacement, TransportPersistence |
| `Scripts` | Main, Main.Blueprints, Main.FloorConstruction, Main.TransportConstruction, Main.TransportPlacement, TransportPanel |
| `Scripts` cutaway | TowerCanvas, TowerCanvas.Input, TowerCanvas.Construction, TowerCanvas.Demolition, TowerCanvas.Floors, TowerCanvas.Lobbies, TowerCanvas.LobbyPreview, TowerCanvas.Scenery |
| `Scripts` checks | Main.DemolitionTests, Main.FloorTests, Main.LobbyTests, Main.WideSiteTests and its `.cs.uid` |
| `tests/VerticalDistrict.Core.Tests` | Program, FloorSpanTests, LobbyTests |
| `tests/VerticalDistrict.Persistence.Tests` | Program, CatalogueMigration, FloorSpanPersistenceCases, LobbyPersistenceCases, PlacementPersistenceCases, TransportPersistenceCases |
| `tests/VerticalDistrict.Transport.Tests` | TransportPlacementCases, TransportFloorSpanCases |
| Other test projects | Finance and Geography Program, Management CivicEndurance, Simulation CivicCenterCases |
| `docs` | WIDE_SITES.md, FEATURES.md, FLOOR_CONSTRUCTION.md, LOBBY_CONSTRUCTION.md, TRANSPORT_PLACEMENT.md, GDD_COVERAGE.md, CONTENT_CATALOGUE.md, DECISIONS.md, PROJECT_STATUS.md and the five wide-*.png screenshots |
