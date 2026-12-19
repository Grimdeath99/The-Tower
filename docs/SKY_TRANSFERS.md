# Sky Lobbies and Skybridges

Open **Build → Structure**. Use **Sky Lobby** for an elevated transfer floor and **Skybridge** for a pedestrian crossing. Keep a regular entrance Lobby on G. Elevated halls have no street arrivals, leases, tenants or rent.

![A morning express arrival crosses from the 3F west hall to the 2F east hall. The traffic inspector shows eight pedestrians still on the bridge.](sky-traffic.png)

## Try the interchange

Open **Scenes/SkyTransfer.tscn** in Godot and run the current scene with F6. In the Windows build, run `VerticalDistrict.exe -- --sky-example` from the extracted game folder. This optional example uses separate save slots. It opens at the morning rush with an express elevator from G to 25 and local lifts serving the upper wings. Watch the first group arrive just after 8 AM. The people come from the normal office simulation.

## Build in your own tower

1. Leave an air gap between two supported floor sections. A Sky Lobby can cover an entire wing. You can place public transport inside the hall before or after building the bridge.
2. Select **Sky Lobby** and choose **1F**, **2F** or **3F**. Drag along a supported floor above G in either direction. Both ends count and the minimum width is two bays. The base floor stays fixed while you drag. Leave clear space above it for the atrium. In an existing tower, any empty upper slabs inside the hall close to walkers.
3. End the first lobby at the inner edge of its wing. Start the opposite lobby at the facing wall. The two base floors must match. Their heights may differ. Release on a green preview to pay once. Escape, a right click, changing tools, losing focus or releasing outside the build area cancels the gesture.
4. Let the clock run until both halls are open. Choose **Skybridge**. Drag between the facing arrows on the lowest level of each hall. The nearest bay of air at either wall also snaps to that wall. A green preview gives the price. A red preview explains what needs to change. The deck occupies only the gap and cannot support rooms, lift shafts or extra floors.

![The bridge preview shows the two landings and an eight-bay clear span priced at $28,000.](sky-quote.png)

### When a bridge needs access

**Amber arrows** mark lobbies that need a public connection. You can build the span now. A finished bridge shows **No path** until both ends have access. Select the bridge and choose **Add transport**. The inspector tells you which side still needs work.

For example, if both lobbies cover their whole wings on 20F and transport stops at 19F, place stairs or escalators on 19F in each wing so they rise into the lobbies. You can also extend a public elevator and enable its 20F stop. A shaft that passes through without stopping provides no access. The bridge opens automatically once both approaches work.

If there are no arrows, check that construction has finished, both lobbies are open and their bases line up. Each hall must reach the edge of its own floor. Leave the entire gap free of floor slabs.

![The 20F bridge inspector identifies both missing approaches and offers Add transport.](sky-access.png)

### Costs and construction time

| Purchase | Default cost | Example on 25 | Work |
|---|---:|---:|---:|
| West Sky Lobby | $1,500 per bay per floor | 8 × 3 = $36,000 | 60 seconds |
| East Sky Lobby | $1,500 per bay per floor | 8 × 2 = $24,000 | 60 seconds |
| Skybridge | $4,000 plus $3,000 per bay of air | 8 bays = $28,000 | 45 seconds |

The example costs **$88,000** in addition to the supporting floors and transport. Construction uses simulation seconds. Pause freezes work and pedestrian travel. Tune prices, work and the 50% refund in `skyRates` in `Data/construction.catalog.json`. Rates are stored in cents. Changing them affects save compatibility for towers with sky construction history.

## Place transport inside a Sky Lobby

![Elevator and three-storey staircase over the west hall, with two-way escalators over the east hall](sky-transport.png)

Select a Sky Lobby and choose **Add transport**, or open **Build → Transport**. A hall stays one public room when you build over it. Use **Inspect room** to select the hall behind a shaft or flight.

- **Elevator**. Drag up or down through the lobby. The base and supported floors can have doors. A shaft crossing a three-storey hall on 25 can serve 25 and 28. Its glass atrium at 26 and 27 has no stops. Express and service lifts retain their own stop and access rules.
- **Stairs or Escalator**. Build a floor over the completed lobby covering all three bays you intend to use. Click the leftmost bay at the lobby base. Check the preview for a full 3 × 2 or 3 × 3 run and its total price. Individual flights can also be repaired. The front-facing escalator carries passengers both ways.
- **Spacing**. Leave a bay between separate installations. Keep the deck free. You can build around compatible existing transport, provided the upper atrium would leave no lift door unsupported. Before shrinking or removing a lobby, move any transport that depends on its support.

## Operate and change a crossing

Choose **Inspect** and click a hall or deck. Click the glass above the walking surface to select the whole hall. **Traffic** shows live counts. **On bridges** counts people physically on the selected deck or the decks attached to a selected hall. **Crossings** increments at the far landing. Switch between today and all time. Today's count resets at midnight.

- **Close** stops new traffic. A dependent deck shows **No path**. Travellers already on the crossing can finish. Other passengers can use a second crossing if the network permits it. **Reopen** restores service when both approaches work.
- **Resize lobby** shows two end handles. Drag either one while keeping the other fixed. An attached entrance must stay put. Expansion costs the added area. A reduction refunds half the removed value. Keep the corridor and any supported upper floors intact.
- **Remove** shows the refund. Remove attached spans before their lobbies. A busy crossing drains before payment. **Cancel removal** restores its previous access setting. **Undo structure** in Build → Structure reverses the most recent structural edit when it is a sky edit. It restores the previous geometry, payment and manual closure. A later structural purchase ends that undo opportunity.
- The example bridge returns **$14,000** on removal. Saving during construction or while a crossing drains preserves the outstanding work and riders.

## Developer checks

Run the main scene with `-- --construction-smoke --sky-smoke` for the interactive scenario. Add `--sky-capture` with a graphical Godot process to write screenshots in `artifacts`. The construction, transport and save suites include malformed saves, concurrent crossings, alternate paths, pending removals and a 250-storey stress case. The artwork lives in `Assets/Cutaway/sky-transfers.png` at 27 × 64 pixels per bay and storey. The deck and front rail are separate layers so pedestrians can pass between them.
