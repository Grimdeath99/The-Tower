# Demolish a room

## Use the hammer

1. Select **Demolish** at the bottom of the left sidebar, or press **X** with the default bindings. You can do this while paused. Finish or discard a blueprint first.
2. Point at the room. Check its name, number, levels, bays and cash change. The striped outline surrounds every part of that room, including a second storey. A lift, person or decoration inside the outline does not become the target.
3. Click once. **Demolish** removes an ordinary empty room immediately. **Review** opens the terms for that specific room and holds the clock. Choose **Cancel** to keep everything, or **Demolish room** to accept. **Blocked** shows a cross and explains what to fix.
4. Click another room deliberately, or press **Escape** or right-click to go back to inspection. Dragging with the button held does not clear a row. Empty space does nothing. To rebuild, select a facility and place it on the cleared bays.

![The striped outline picks the complete two-storey atrium around a passenger shaft. The readout shows $15,000 salvage.](demolition-target.png)

**What stays** — Slabs, neighboring rooms, shared stairs, elevator shafts and unrelated jobs keep their identities. Removing a tall room leaves existing openings intact. You still need the usual floor coverage, permits and access to build a replacement. For an empty outer level use **Build → Rooms → Remove floor**. Transport has its own removal control.

## Read the terms

Salvage is half the actual construction spending, rounded down to the cent once. A $22,000 office returns $11,000. The separate receipts for a parking stay can increase the net amount shown. Posted payments and historical reports remain available in Finances.

![An office lease with eight assigned workers. The offer explains the end of the lease and the $11,000 net cash change.](demolition-confirm.png)

| Target | Result |
|---|---|
| Office or rented studio | The lease ends. Work and home assignments are released. No future rent accrues to the removed room. |
| Hotel | An unarrived booking cancels for free. A checked-in guest checks out early and the existing prepaid stay charge stands. |
| Café or shop | Customers leave and unpaid orders are abandoned. Completed purchases remain paid. |
| Cinema or event | The screening or event ends. Guests who never arrived pay nothing. Completed admissions and paid preparation costs stand. |
| Parking | Only drivers currently parked pay the departure price, once each, separately from salvage. |
| Service job or depot | Removing the target cancels its job and sends the worker to their surviving depot. Removing the depot frees claims for reassignment and routes dispatched workers out. Surviving rooms and their staffing remain in place. Future wages follow the remaining staffing allocations. |
| Other eligible facilities | Their operating state, future upkeep and live capacity disappear. No generic demolition fee applies. |

People keep their IDs and physical positions. Walkers finish the current step, stair users finish their flight, and riders stay in the same car to a valid stop. Their onward routes use existing circulation. Residents and employees remain in the simulation until they reach an exit. Save during departure to resume the same journeys later.

## When removal is blocked

![Blocked entrance lobby. The preview explains that people still need it.](demolition-blocked.png)

- **Entrance and structure.** Lobbies remain protected while people are present. Remove dependent ceiling slabs or reroute transport passing through an upper lobby volume first. Without a ground lobby on G you cannot add floors.
- **No safe path.** Restore the necessary passenger or service route, including an open entrance. The command identifies the affected person or worker.
- **Condominium.** Close a pending sale and wait for prospective residents to leave. For a sold home use **Repurchase ownership**. You need cash for the full recorded purchase price before salvage. Let the household physically depart, then demolish the empty unit.
- **Unpaid period.** Settle the outstanding invoice first. Demolition cannot erase a bill or use anticipated salvage to finance a buyback.
- **Changed offer.** A stale offer cannot remove a new tenant, a changed stay or a replacement room. Review again. Repeating an old command gives no second payment.

For a [Decor](DECOR.md) room or a furnished lobby or atrium, pause before demolition. **Build → Decor → Undo** can restore that removal immediately, before any other change. To remove an individual decoration, use **Decor → Inspect → Remove**. A canceled or rejected command leaves the current tower unchanged.

## Test tower and evidence

Open **Scenes/Demolition.tscn** in Godot 4.7.2 .NET and press **F6**. The mixed-use tower starts paused. Try the shop on G, the two-storey atrium around the lift, the occupied office to its left, the reserved hotel to its right, and the service room on G with a worker headed to the closed office. The scene uses normal purchases and simulated time to reach that state. It is a developer scene. Players can use the hammer in any district.

The following checks ran with real Godot viewport input dispatched by an automated test, plus independent simulation tests. The rendered run used the Windows OpenGL compatibility renderer. Godot MCP also launched the dedicated fixture after the existing player session had stopped. The A–N results below come from the isolated input and command tests.

| Check | Executed result |
|---|---|
| A, B | Removed an empty facility on one press, preserved the floor, rebuilt an atrium and placed an office on the same bays. |
| C, D | Hovered opposite corners and both storeys. Removed one atrium at the shaft and a rebuilt instance at its upper corner. Both levels, both neighboring tenants and the lift survived. |
| E | Held through another room, released, clicked gaps and the exposed shaft, then retried an obsolete offer after rebuilding. No extra demolition, payment or floor removal. |
| F, G | Confirmed a leased office while some employees were inside and others traveling. Checked all actor IDs, the rider's same car, stop, height and new destination. Simulation tests also exercised transfer queues, walking steps, stairs and service disruption. |
| H | Clicked a reserved hotel and assigned depot. Command tests also covered a paid stay, service targets, food, retail, cinema, scheduled and active events, and parking. |
| I | Clicked the protected lobby and canceled a real dialog at text size 20. Command tests rejected lost access, an unfunded repurchase and an unpaid wage invoice without partial changes. |
| J | Compared cash to the quote, preserved the ledger prefix and checked individual receipts, canceled obligations and duplicate submissions. |
| K | Saved through the game and reloaded while people were leaving. Both runs matched after 1,800 more ticks. The residential test also crossed the next billing boundary without collecting rent. |
| L, M, N | Panned and zoomed, clicked the toolbar, a tab with a room directly under it and dialog buttons. Confirmed no time passed while paused or during review. |

## Reproduce from the repository root

```powershell
dotnet build VerticalDistrict.Game.csproj --no-restore --nologo
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release -- "Demolition:"
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release --no-restore -- Demolition
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release --no-restore
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path . --log-file .build/demolition-headless.log -- --construction-smoke --demolition-smoke
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . --audio-driver Dummy --log-file .build/demolition-render.log -- --construction-smoke --demolition-smoke --management-captures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

The paths above match the development machine. On a fresh checkout restore the solution first and use your installed engine path. The full construction check also runs the demolition tests.

## Implementation and file list

The canvas sends one stable room ID. Both the hammer and the inspector use `GameSession.QuoteDemolition` and `GameSession.DemolishRoom`. Confirmation captures the session and offer. Commit checks the room, agreements, people, routes and finances again. The existing `ConstructionWorld.DemolishRoom` owns the footprint and single salvage entry. Its topology change invalidates cached paths. No extra floor or room object is created.

Version 9 saves accept an optional historical `DisplacedFromRoomId`. Omission means ordinary activity, as in older saves. During a departure the active destination is a surviving lobby and the saved historical ID must match a demolition in the ledger. This additive field needs no rewrite of existing saves. A job returning to a surviving depot uses the existing return state. Unconfirmed offers are transient.

| Directory | Files added or edited for this change |
|---|---|
| `Scenes/` | `Demolition.tscn` |
| `Scripts/` | `Main.cs`, `Main.BuildSidebar.cs`, `Main.Input.cs`, `Main.Management.cs`, `Main.PropertyPanel.cs`, `Main.Demolition.cs`, `Main.DemolitionTests.cs`, `DemolitionArt.cs`, `TowerCanvas.cs`, `TowerCanvas.Demolition.cs` and Godot-generated UID files for new scripts |
| `src/VerticalDistrict.Core/Simulation/` | `GameSession.Commands.cs`, `GameSession.Demolition.cs`, `GameSession.Displacement.cs`, `GameSession.Businesses.cs`, `GameSession.Commerce.cs`, `GameSession.Finances.cs`, `GameSession.Inspection.cs`, `GameSession.ManagementPersistence.cs`, `GameSession.Persistence.cs`, `GameSession.Services.cs`, `OperationState.cs` |
| `src/VerticalDistrict.Core/Transport/` | `TransportDiversion.cs` |
| `tests/VerticalDistrict.Management.Tests/` | `Program.cs`, `DemolitionBusinessCases.cs`, `DemolitionSafetyCases.cs` |
| `tests/VerticalDistrict.Simulation.Tests/` | `Program.cs`, `RoomDisplacementCases.cs` |
| `docs/` | `DEMOLITION.md`, `FEATURES.md`, `PROJECT_STATUS.md`, `FLOOR_CONSTRUCTION.md`, `MANAGEMENT_LOOP.md`, `RETAIL_OPERATIONS.md`, `demolition-target.png`, `demolition-confirm.png`, `demolition-blocked.png` |
| Repository and packaging | `README.md`, `tools/export-windows.ps1` |
