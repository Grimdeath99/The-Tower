# Lobby construction

Godot 4.7.2 .NET · C# · 2026-12-12

## Start with the street

Choose **New Game → Empty foundation → Start Game**. Press **L** or select **Build → Rooms → Lobby**. Choose a height and hold the left mouse button on **G**, the street level. Drag across the frontage in either direction and release. A click buys one bay. The yellow outline marks the starting bay. You can move the camera or cross the anchor without changing the level or height.

| Height and style | Rows reserved | First regular slab | Price per new bay | Ten bays |
|---|---|---|---:|---:|
| 1 Floor · Street Lobby | G | 01 | $2,000 | $20,000 |
| 2 Floors · Gallery Lobby | G and 01 | 02 | $3,250 | $32,500 |
| 3 Floors · Grand Lobby | G, 01 and 02 | 03 | $4,750 | $47,500 |

Add floors or basements with **F** after building the lobby. In **Blueprint**, stage the entrance before any slabs. A ground lobby that is closed to the public still provides physical support. Reopen it for arrivals. The starting foundation by itself and a transfer hall upstairs do not meet the ground-lobby requirement.

![Floor construction is blocked until a street lobby exists](lobby-required.png)

A lobby needs clear space across its full height. Try the three versions on separate foundations or run the included **Scenes/LobbyPlacement.tscn** scene in Godot with **F6**. It starts paused with a café, two wings, offices and an elevator. Bays **7–24** are available on G. Use **V** and click any visible part of a hall to inspect its full footprint.

![Street Lobby with ten bays](lobby-1.png)

![Gallery Lobby with twelve bays](lobby-2.png)

![Grand Lobby with fourteen bays](lobby-3.png)

## Extend or cancel

The preview outlines the entire volume. A **+** marks new work, an **=** marks existing work and an **X** marks a blocked selection. The label over the ceiling identifies the first ordinary floor you can build. The quote includes the ceiling structure. A normal floor above the hall is a separate purchase.

![Height locked during a sideways drag](lobby-preview.png)

Try building a triple-height lobby across bays 10–19. Start the next drag at 15 and release at 7. The quote includes six existing bays and three new ones for **$14,250**. Selecting the existing hall again costs $0 and creates no transaction. A matching extension retains the room ID, opening state, operating records and people. The access point is the left edge on G. A person already heading to an earlier entrance can finish that route.

![Extending a populated hall to the left](lobby-extension.png)

A detached drag, a different height, an intervening room or slab, or inadequate cash blocks the entire purchase. Release over a panel, press Escape, right click, change tools, change height or leave the window focus to cancel. Switching heights never converts an existing hall.

![An occupied office blocks the entire proposed extension](lobby-conflict.png)

## Structure, access and balance

- The three catalogue entries `lobby-1`, `lobby-2` and `lobby-3` share the existing public lobby model. They inherit its rank, opening hours, staff and upkeep once per room. Height does not multiply street arrivals. The one-floor rate retains the current six-bay price of $12,000. The taller rates are provisional independent balance choices. The minimum width is one bay. The standard plot is [256 bays across](WIDE_SITES.md).
- The player command in `GameSession` checks the street lobby on preview, blueprint replay and release, including extensions and excavations. The low-level structural builder also serves scenario setup and migration. It can reconstruct pre-rule layouts in their original transaction order. Those saves need a ground lobby for further floor construction.
- Each lobby is one room on G. Its footprint stores width and height. The upper void and ceiling support are derived from that room. Only G carries lobby foot traffic. A sealed shaft can pass through a tall lobby between real supporting floors. It gains no landing, stop, walk connection or stair endpoint in the void. Exterior wings and level 249 retain their normal limits.
- A successful release posts one capital expense and one topology change. The transaction records the variant, new bays and prior coverage. Rejected releases, preview, undo and paid overlap leave the live ledger unchanged. Demolition uses half of the actual construction and extension spending. Remove dependent slabs or shafts first and clear the existing operational safeguards.
- Construction schema 4 records variable lobby history. Schemas 1–3 keep fixed six-by-one rooms, including adjacent ground sections and upper transfer lobbies. A legacy site with several adjoining lobby IDs can grow one outside edge at a time. A single modern lobby can grow both edges at once. Older game binaries cannot read the new schema.
- The lobby interiors are original modular pixel artwork generated in the cutaway renderer. Glazing, doorways, reception desks, plants and lamps are drawn at their own scales. There is no automated height conversion, stepped roof or mezzanine tool.

## Files changed for the lobby

| Area | Paths relative to the project root |
|---|---|
| Catalogue and construction | `Data/construction.catalog.json`, `src/VerticalDistrict.Core/ContentCatalog.cs`, `ConstructionWorld.cs`, `ConstructionWorld.Lobbies.cs`, `ConstructionWorld.Floors.cs` |
| Session | Under `src/VerticalDistrict.Core/Simulation`, the `GameSession` files for Commands, Neighborhood, Retail, Inspection, Finances, FinancePersistence, ManagementPersistence and Persistence |
| Saved structures | Under `src/VerticalDistrict.Core/Persistence`, `ConstructionSnapshot.cs` and `ConstructionWorld.Persistence.cs` |
| Transport | Under `src/VerticalDistrict.Core/Transport`, `TransportPlacement.cs`, `TransportSystem.cs`, `TransportResize.cs` and `TransportPersistence.cs` |
| Building controls | Under `Scripts`, `Main.cs` and the `Main` files for LobbyConstruction, FloorConstruction, BuildSidebar, Blueprints, Catalogue, CivicCenter, Dashboard, PropertyPanel, Finances and TransportConstruction |
| Cutaway | Under `Scripts`, `TowerCanvas.cs` and the `TowerCanvas` files for Floors, LobbyPreview, Lobbies, Interiors, Scenery and Inspection |
| Scene and tests | `Scenes/LobbyPlacement.tscn`, `Scripts/Main.LobbyTests.cs`, `Scripts/Main.FloorTests.cs`, the Core, Transport, Persistence and Simulation test entry points, `LobbyTests.cs`, `TransportLobbyCases.cs` and `LobbyPersistenceCases.cs` |
| Documentation | `README.md`, `tools/export-windows.ps1`, this guide, the seven lobby captures, FEATURES, FEATURE_MATRIX, GDD_COVERAGE, CONTENT_CATALOGUE, FLOOR_CONSTRUCTION and PROJECT_STATUS under `docs` |

## Reproduce the checks

Run these commands in PowerShell from the project root. The full verifier builds the solution, runs the test projects and exercises the main scene. The graphical run also writes the seven screenshots to `artifacts`. The last command requires the matching Windows export templates.

```powershell
dotnet build VerticalDistrict.Game.csproj --no-restore --nologo
dotnet run --project tests/VerticalDistrict.Core.Tests -c Release --no-restore
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release --no-restore
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release --no-restore
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path . --log-file .build/lobby-headless.log -- --construction-smoke --lobby-smoke
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . --audio-driver Dummy --log-file .build/lobby-render.log -- --construction-smoke --lobby-smoke --management-captures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

## Verification evidence

| Check | What ran |
|---|---|
| Entrance prerequisite | Empty-site mouse drags on 01 and B1, a blocked blueprint, a lobby followed by a floor in the same blueprint and removal of the last lobby while the button was down. Session tests cover old sites, a transfer lobby and a temporarily closed entrance. |
| A–F | Real Godot viewport button clicks and mouse drags for all three variants, reversed endpoints, crossing the anchor, vertical motion, click selection high in the hall, upper room and floor rejection, paid slab and office above. |
| G–L | Base walking, missing corridors, lift stops and landings, reloading the lift, matching extension with a live queue and rider, attempted extension under an occupied office, disconnected and mismatched proposals, adjacent room preservation. |
| M–O | Escape, height change, tool change, focus notification, UI release, cash and geometry changes, pan, zoom, 20-point interface text, saving while held and reload for each height. |
| Godot MCP | A separate test instance ran the built lobby scene. MCP clicked the height buttons, pressed on G, moved up while dragging and released. It built the Street Lobby at 10 bays for $20,000, Gallery at 12 bays for $39,000 and Grand at 16 bays for $76,000. A second MCP run on the updated build rejected a 12-bay floor on 01 with unchanged cash. After building a 12-bay Gallery Lobby for $39,000, it built the slab on 02 for $1,875. |

The focus test sent the Godot focus-loss notification. Physical Alt+Tab, touch input and other operating systems were not exercised. Sandboxed headless Godot logged a Windows root certificate store diagnostic. The offline checks do not use network certificates.
