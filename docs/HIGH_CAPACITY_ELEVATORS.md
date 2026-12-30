# High-capacity elevators

Open **Build → Transport**. Local, Express, Service, Large Capacity and Express Large Capacity elevators are grouped together. Pick an elevator, hold the left mouse button on the first floor, drag up or down and release on the last floor. The shaft stays in the column where you started. The tool stays selected so you can build another shaft. Press **Esc** when finished.

![All five elevator tools in the Transport sidebar](high-lift-transport.png)

The two high-capacity models unlock at **Rank 3 · District**. Dragging builds one shaft with one car. Large Capacity starts with every usable landing enabled. Express Large Capacity starts with the two endpoints enabled. Use **Bank options** or **F9** for extra express stops, multiple shafts, up to eight cars per shaft or keyboard placement.

## Automatic machinery rooms

Every elevator includes a machinery room **one level above the top of each shaft**. An elevator that ends on F10 has its machinery on F11, even if F10 is the roof. You don't need an extra floor, a separate utility room or another purchase. The quoted price includes the equipment.

The machinery moves when a shaft is extended or shortened and disappears when you demolish the bank. Cars sharing a shaft share one drive. Parallel shafts have one drive each. The wheel turns during travel. Click the machinery to inspect its bank, or use **Inspect room** for a tenant space behind it.

The **Lift Service Workshop** in Utilities is an optional upgrade that reduces new wear by 25%.

## Compare one shaft

Choose one to four parallel shafts with one to eight independently dispatched cars in each. Adding cars keeps the same width and one machinery room per shaft. Use the [eight-car guide](ELEVATOR_MANAGEMENT.md) to compare prices and set up routes.

| Per shaft with one car | Large Capacity | Express Large Capacity |
|---|---:|---:|
| Seats | 24 | 32 |
| Footprint per shaft on each floor | 2 × 1 bays | 3 × 1 bays |
| Initial stops | Every usable landing | Endpoints and optional intermediate stops |
| Default travel time per floor | 2 game seconds | 2 game seconds |
| Default door times | 2 seconds to open, 2 to close | 2 seconds to open, 2 to close |
| Enabled power | 24 kW | 38 kW |
| Daily upkeep | $360 | $640 |
| Car and automatic machinery | $48,000 + $8,000 | $84,000 + $14,000 |
| Shaft per level | $2,400 | $3,400 |

With eight cars, a Large Capacity shaft occupies **2 bays** and seats **192 people**. An Express Large Capacity shaft occupies **3 bays** and seats **256 people**.

Both use ordinary elevator dispatch. An empty car answers its oldest assigned call. With riders aboard, it heads for the nearest requested destination. If seats are available, it can pick up someone traveling in the same direction along the way. For example, a rider going from G to F5 travels straight to F5 unless somebody needs a stop in between. Enabling F1 through F4 lets people call the car there.

## Place the shaft

Both models use the same placement rules as ordinary public elevators.

- Drag between any two supported floors within your permit, including basements. You can finish on the highest built floor. The machinery appears automatically above it.
- You can build through existing rooms and place rooms behind the shaft later. A tall entrance or Sky Lobby can host a landing at its base. The car passes through the open space above it without opening its doors.
- Other shafts, stairs, escalators and protected spaces such as bridge decks still need clearance. Check the preview across the entire width.
- You can build a disconnected shaft and connect it later. If the preview warns about access, provide a route from the street lobby to a served landing before expecting riders.

## Extend a shaft and add stops

Select a car and choose **Edit extent**, or open **Build → Transport → Edit shaft extent**. Drag the **TOP** or **BOTTOM** handle to a supported floor. All shafts in the bank extend together. Each added level costs **$2,400 per Large Capacity shaft** or **$3,400 per Express Large Capacity shaft**. The machinery moves automatically.

Existing cars keep their routes. Click a floor marked **×** in the inspector to enable it. Click again to skip it. Both models can serve consecutive floors. When cars share the bank route, a click changes every car. You can also choose **F10 → Configure bank → All floors** and apply the change.

For individual routes, the inspector shows which car and period you are editing. A click changes only that selection. Use **F10** to edit other periods or cars.

To shorten the bank, remove stops beyond the new end from every car and schedule. Wait until the cars are stopped and empty inside the remaining shaft and no riders are waiting or approaching. Drag the handle inward. Shortening gives no refund.

## Optional bank settings

![Bank options showing the cost, stops and power for an express bank](high-lift-picker.png)

1. Press **F9** or choose **Bank options** to pause the game while you plan. Pick Large Capacity or Express Large Capacity. For a transfer, choose a Sky Lobby where local cars serve the surrounding floors.
2. Enter **0** for G, **25** for F25 and **1** for both Shafts and Cars per shaft. For express service, enter **10, 20** for intermediate stops or leave the field blank for a direct run. Both endpoints count. The Large Capacity bank takes **2 bays × 26 levels** and costs **$118,400**. The express bank takes **3 bays × 26 levels** and costs **$186,400**. The machinery appears on F26 automatically and is included in the price.
3. Choose **Place shaft** or press **Ctrl/Cmd + Enter**. Click the leftmost bay to use your planned stops. Alternatively, drag up or down to replace both endpoints. All intermediate stops must still fit. Use **Left / Right** and **Enter** to place with the keyboard.
4. Check the preview. If placement fails, read the reason and try another column. **Escape** or **right-click** cancels the preview for free. You pay only when placement succeeds. Press **F6** to adjust interface size independently of world zoom.

In the floor fields, use **0** for G and negative numbers for basements. For example, enter **-1** for B1. The tower permit sets the height and basement limits.

Increase **Cars per shaft** to eight and compare the preview. From G to 25 the total becomes **$454,400** for Large Capacity or **$774,400** for Express Large Capacity. The outline stays the same.

![One shaft with eight cars placed at the edge of a floor](high-lift-eight-shaft.png)

## Operate and maintain the bank

![Two powered express lanes with riders and the second lane selected](high-lift-bank.png)

Use **Inspect transport** to check a shaft, or double-click a numbered car to see its riders, stops and queue. The crowd marker appears during boarding when at least three quarters of the seats are occupied. Bypassed floors have no doors. For a transfer, make sure both banks stop at the same accessible landing.

- **Power.** Four enabled express cars draw 152 kW. If the grid cannot supply them all, expand supply or use **F10 → Cars → Suspend car** to pause individual cars. A paused or unpowered car stops accepting riders. Passengers leave at the current landing during boarding or at the next served stop during travel and seek a new route.
- **Costs.** Every installed car incurs upkeep at midnight, including paused and unpowered cars. Electricity is billed separately. Construction is a one-time expense.
- **Service.** Inspect the shaft for condition and [maintenance and removal options](DEMOLITION.md#maintain-an-elevator). Press **F10** for [Elevator Management](ELEVATOR_MANAGEMENT.md) to edit stops and standby, add cars, suspend service or remove an empty car. Removing a car keeps its shaft for a lower-cost refit.
- **Saves.** Normal tower saves keep the bank, passengers and progress of each car. Keep a separate save if you plan to return to an older version of the game.
