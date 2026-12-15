# Vertical District · Dining catalogue

Open **Build → Leisure** to find **Restaurants** and **Cafés & Coffee Shops**. The first menu item in each row is the default. Changing the selected offering or asking price affects future orders in that room. An accepted order keeps its quoted price.

## Registry audit

The original **Corner Cafe** (`cafe`) offers a classic menu at $18 and a lunch menu at $27. It retains its four bays, eight customer places, two staff, 08:00–22:00 hours and existing service queue. Its two menus and service model differ from the new venues with dedicated equipment, timed kitchen starts and seat assignments. All 32 proposals add a distinct choice, including the Neighbourhood Coffee Shop with sixteen seats and pickup service.

The retail Bakery Shop, packaged groceries and Gourmet Gift Shop stay in Shops. Guest accommodation stays in Hotel. Residents and hotel guests can visit public dining venues. All 13 locations share these definitions, menus, hours and rank gates.

## Menu and artwork index

Each row names the facility ID in `Data/construction.catalog.json`. Append `-1` or `-2` for the two product IDs in `Data/simulation.rules.json`. Each product belongs to one kitchen. The same facility ID selects its pixel art. The game draws each room from its own palette, counters and furnishings.

- `Scripts/TowerCanvas.DiningArt.cs` selects the palette and layout.
- `Scripts/TowerCanvas.DiningEquipment.cs` draws kitchen equipment and counters.
- `Scripts/TowerCanvas.DiningActivity.cs` draws service activity.

The $27 Corner Cafe lunch anchors all prices. Each menu charge is 2,700 cents times the listed index divided by 100. Every supplied index gives an exact whole-cent result. The kitchen pays the existing ingredient cost of 30% of the catalogue charge, rounded up to the next cent when needed. A discount changes the guest’s payment and leaves that cost intact.

### Restaurants

| Venue | Outcome | Room and art ID | Default · index · price | Alternative · index · price |
|---|---|---|---|---|
| Rice Bowl Counter | Added | `rice-bowl-counter` | Chicken rice bowl · 90 · $24.30 | Mushroom rice bowl · 80 · $21.60 |
| Sandwich Deli | Added | `sandwich-deli` | Toasted club sandwich · 95 · $25.65 | Cheese baguette · 75 · $20.25 |
| Noodle Bar | Added | `noodle-bar` | Miso ramen · 105 · $28.35 | Vegetable udon · 90 · $24.30 |
| Burger Grill | Added | `burger-grill` | Cheeseburger meal · 110 · $29.70 | Bean burger · 85 · $22.95 |
| Dumpling Kitchen | Added | `dumpling-kitchen` | Steamed dumpling set · 95 · $25.65 | Pan-fried dumpling set · 105 · $28.35 |
| Taco Counter | Added | `taco-counter` | Grilled chicken tacos · 90 · $24.30 | Black bean tacos · 80 · $21.60 |
| Family Diner | Added | `family-diner` | Roast chicken plate · 120 · $32.40 | Pancake breakfast · 90 · $24.30 |
| Pizza Kitchen | Added | `pizza-kitchen` | Margherita pizza · 120 · $32.40 | Roasted vegetable pizza · 135 · $36.45 |
| Curry House | Added | `curry-house` | Chicken curry and rice · 105 · $28.35 | Chickpea curry and rice · 95 · $25.65 |
| Pasta Trattoria | Added | `pasta-trattoria` | Pesto linguine · 135 · $36.45 | Tomato ravioli · 145 · $39.15 |
| Tower Canteen | Added | `tower-canteen` | Daily lunch tray · 80 · $21.60 | Vegetable lunch tray · 70 · $18.90 |
| Conveyor Sushi | Added | `conveyor-sushi` | Salmon sushi selection · 155 · $41.85 | Cucumber roll selection · 105 · $28.35 |
| Korean Barbecue | Added | `korean-barbecue` | Grilled beef set · 195 · $52.65 | Mushroom barbecue set · 150 · $40.50 |
| Hot Pot Restaurant | Added | `hot-pot-restaurant` | Seafood hot pot · 190 · $51.30 | Garden hot pot · 145 · $39.15 |
| Levantine Mezze House | Added | `levantine-mezze-house` | Mixed mezze platter · 135 · $36.45 | Falafel plate · 110 · $29.70 |
| Garden Bistro | Added | `garden-bistro` | Seasonal grain salad · 125 · $33.75 | Grilled vegetable wrap · 105 · $28.35 |
| Seafood Grill | Added | `seafood-grill` | Grilled fish platter · 210 · $56.70 | Prawn skewers and rice · 180 · $48.60 |
| Steakhouse | Added | `steakhouse` | Grilled steak dinner · 240 · $64.80 | Roasted mushroom dinner · 160 · $43.20 |
| Skyline Brasserie | Added | `skyline-brasserie` | Herb roast dinner · 215 · $58.05 | Wild mushroom risotto · 185 · $49.95 |
| Chef’s Tasting Room | Added | `chefs-tasting-room` | Seasonal tasting menu · 340 · $91.80 | Garden tasting menu · 300 · $81 |

### Cafés & Coffee Shops

| Venue | Outcome | Room and art ID | Default · index · price | Alternative · index · price |
|---|---|---|---|---|
| Espresso Kiosk | Added | `espresso-kiosk` | Double espresso · 35 · $9.45 | Flat white · 45 · $12.15 |
| Juice and Smoothie Bar | Added | `juice-and-smoothie-bar` | Mango smoothie · 60 · $16.20 | Fresh orange juice · 45 · $12.15 |
| Bubble Tea Shop | Added | `bubble-tea-shop` | Pearl milk tea · 55 · $14.85 | Peach iced tea · 45 · $12.15 |
| Matcha Stand | Added | `matcha-stand` | Matcha latte · 65 · $17.55 | Whisked matcha · 55 · $14.85 |
| Breakfast Café | Added | `breakfast-cafe` | Egg toast with coffee · 95 · $25.65 | Fruit and oat bowl · 75 · $20.25 |
| Neighbourhood Coffee Shop | Added | `neighbourhood-coffee-shop` | Cappuccino · 50 · $13.50 | Iced latte · 55 · $14.85 |
| Pour-Over Coffee House | Added | `pour-over-coffee-house` | Single-origin pour-over · 80 · $21.60 | House filter coffee · 60 · $16.20 |
| Afternoon Tea Lounge | Added | `afternoon-tea-lounge` | Afternoon tea set · 135 · $36.45 | Jasmine tea and buns · 95 · $25.65 |
| Crêpe Café | Added | `crepe-cafe` | Strawberry crêpe · 70 · $18.90 | Lemon crêpe · 55 · $14.85 |
| Gelato Parlour | Added | `gelato-parlour` | Double scoop cone · 55 · $14.85 | Fruit sorbet cup · 45 · $12.15 |
| Patisserie Café | Added | `patisserie-cafe` | Fruit tart and coffee · 90 · $24.30 | Éclair and tea · 80 · $21.60 |
| Parfait and Dessert Lounge | Added | `parfait-and-dessert-lounge` | Berry parfait · 105 · $28.35 | Chocolate sundae · 90 · $24.30 |

## Space and costs

All rooms are one floor high. S takes four bays, M six, L eight and XL ten. Build cost is paid once. Payroll is the daily salary per staff member multiplied by the number assigned. Hours are local, with opening inclusive and closing exclusive.

| Venue | Rank | Size · bays | Hours | Build cost | Daily upkeep | Staff | Daily pay each |
|---|---:|---|---|---:|---:|---:|---:|
| Rice Bowl Counter | 1 | S · 4 | 11–16 | $17,000 | $22 | 2 | $55 |
| Sandwich Deli | 1 | S · 4 | 07–18 | $17,000 | $22 | 2 | $55 |
| Noodle Bar | 2 | M · 6 | 11–23 | $26,000 | $35 | 2 | $60 |
| Burger Grill | 2 | M · 6 | 10–23 | $28,500 | $38 | 3 | $60 |
| Dumpling Kitchen | 2 | M · 6 | 10–21 | $26,000 | $35 | 2 | $60 |
| Taco Counter | 2 | S · 4 | 11–23 | $20,000 | $27 | 2 | $60 |
| Family Diner | 2 | L · 8 | 07–22 | $42,000 | $55 | 4 | $60 |
| Pizza Kitchen | 3 | L · 8 | 11–23 | $40,000 | $54 | 4 | $65 |
| Curry House | 3 | M · 6 | 11–21 | $31,500 | $43 | 3 | $65 |
| Pasta Trattoria | 3 | M · 6 | 11–22 | $36,500 | $49 | 3 | $65 |
| Tower Canteen | 3 | XL · 10 | 11–15 | $48,500 | $65 | 5 | $65 |
| Conveyor Sushi | 4 | L · 8 | 11–22 | $43,000 | $59 | 4 | $70 |
| Korean Barbecue | 4 | L · 8 | 16–23 | $50,500 | $68 | 5 | $70 |
| Hot Pot Restaurant | 4 | L · 8 | 12–23 | $50,500 | $68 | 5 | $70 |
| Levantine Mezze House | 3 | M · 6 | 12–22 | $36,500 | $49 | 3 | $65 |
| Garden Bistro | 4 | M · 6 | 10–20 | $34,500 | $48 | 3 | $70 |
| Seafood Grill | 5 | L · 8 | 12–23 | $53,500 | $73 | 5 | $75 |
| Steakhouse | 5 | L · 8 | 16–23 | $53,500 | $73 | 5 | $75 |
| Skyline Brasserie | 6 | XL · 10 | 11–23 | $67,500 | $92 | 7 | $80 |
| Chef’s Tasting Room | 7 | M · 6 | 17–23 | $53,500 | $75 | 5 | $85 |
| Espresso Kiosk | 1 | S · 4 | 06–17 | $14,500 | $19 | 1 | $55 |
| Juice and Smoothie Bar | 2 | S · 4 | 07–19 | $20,000 | $27 | 2 | $60 |
| Bubble Tea Shop | 2 | S · 4 | 11–22 | $20,000 | $27 | 2 | $60 |
| Matcha Stand | 3 | S · 4 | 08–19 | $20,500 | $29 | 1 | $65 |
| Breakfast Café | 1 | M · 6 | 06–14 | $25,500 | $33 | 3 | $55 |
| Neighbourhood Coffee Shop | 2 | M · 6 | 07–21 | $26,000 | $35 | 2 | $60 |
| Pour-Over Coffee House | 3 | S · 4 | 08–18 | $23,000 | $32 | 2 | $65 |
| Afternoon Tea Lounge | 5 | M · 6 | 12–19 | $42,500 | $59 | 3 | $75 |
| Crêpe Café | 2 | S · 4 | 10–21 | $20,000 | $27 | 2 | $60 |
| Gelato Parlour | 2 | S · 4 | 11–22 | $20,000 | $27 | 2 | $60 |
| Patisserie Café | 3 | M · 6 | 08–19 | $31,500 | $43 | 3 | $65 |
| Parfait and Dessert Lounge | 4 | M · 6 | 14–23 | $39,500 | $54 | 3 | $70 |

## Service and bottlenecks

**Starts/h** is the shared rate for both channels at normal staffing. **Prep** is the time in minutes from a start to the ready order. **Cycle** is the seat time in minutes through clearing. Table service includes normal preparation. At a counter or a mixed venue the cycle starts at handoff. An earlier seat hold also takes a place out of circulation. **Places** is the room’s guest capacity, including space for pickup customers. Staff and the outside line are separate.

For example, Pizza Kitchen can start one order every two minutes. Three six-minute preparations can overlap. A boxed pizza takes the same oven time as a seated order. At the Chef’s Tasting Room, twelve seats with ninety-minute cycles limit steady seating to about eight guests an hour even with ten preparation starts available.

| Venue | Need | Service | Seats | Places | Starts/h | Prep | Cycle |
|---|---|---|---:|---:|---:|---:|---:|
| Rice Bowl Counter | Meal | Pickup | N/A | 6 | 48 | 3 | N/A |
| Sandwich Deli | Meal | Mixed | 6 | 12 | 36 | 4 | 16 |
| Noodle Bar | Meal | Counter | 12 | 12 | 36 | 5 | 16 |
| Burger Grill | Meal | Mixed | 16 | 25 | 36 | 6 | 22 |
| Dumpling Kitchen | Meal | Mixed | 10 | 16 | 24 | 7 | 18 |
| Taco Counter | Meal | Pickup | N/A | 6 | 48 | 3 | N/A |
| Family Diner | Meal | Table | 28 | 28 | 32 | 8 | 36 |
| Pizza Kitchen | Meal | Mixed | 22 | 34 | 30 | 6 | 26 |
| Curry House | Meal | Mixed | 14 | 23 | 45 | 4 | 18 |
| Pasta Trattoria | Meal | Table | 18 | 18 | 24 | 9 | 38 |
| Tower Canteen | Meal | Counter | 48 | 48 | 96 | 3 | 18 |
| Conveyor Sushi | Meal | Counter | 24 | 24 | 60 | 3 | 22 |
| Korean Barbecue | Meal | Table | 24 | 24 | 24 | 10 | 52 |
| Hot Pot Restaurant | Meal | Table | 28 | 28 | 24 | 11 | 54 |
| Levantine Mezze House | Meal | Table | 20 | 20 | 24 | 7 | 36 |
| Garden Bistro | Meal | Mixed | 14 | 23 | 32 | 5 | 23 |
| Seafood Grill | Meal | Table | 24 | 24 | 18 | 13 | 44 |
| Steakhouse | Meal | Table | 22 | 22 | 20 | 11 | 48 |
| Skyline Brasserie | Meal | Table | 36 | 36 | 44 | 9 | 42 |
| Chef’s Tasting Room | Meal | Table | 12 | 12 | 10 | 12 | 90 |
| Espresso Kiosk | Drink | Pickup | N/A | 4 | 40 | 3 | N/A |
| Juice and Smoothie Bar | Drink | Pickup | N/A | 6 | 30 | 4 | N/A |
| Bubble Tea Shop | Drink | Pickup | N/A | 6 | 42 | 3 | N/A |
| Matcha Stand | Drink | Pickup | N/A | 4 | 20 | 5 | N/A |
| Breakfast Café | Meal | Mixed | 14 | 23 | 36 | 5 | 20 |
| Neighbourhood Coffee Shop | Drink | Mixed | 16 | 22 | 30 | 4 | 25 |
| Pour-Over Coffee House | Drink | Counter | 8 | 8 | 16 | 6 | 24 |
| Afternoon Tea Lounge | Drink | Table | 18 | 18 | 16 | 7 | 55 |
| Crêpe Café | Snack | Mixed | 6 | 12 | 20 | 5 | 16 |
| Gelato Parlour | Snack | Mixed | 6 | 12 | 48 | 2 | 12 |
| Patisserie Café | Snack | Mixed | 12 | 21 | 32 | 4 | 24 |
| Parfait and Dessert Lounge | Snack | Table | 16 | 16 | 16 | 8 | 38 |

## Tuning notes

The companion dining JSON was unavailable. The venue names, ranks, sizes, hours, seats, staffing levels, service modes, orders and price indices follow the supplied brief. The costs, wages, arrival timing, menu interests and most preparation and seating times are provisional balance choices. The examples above preserve the stated Tasting Room limit and use the six-minute, thirty-start kitchen example for Pizza Kitchen. The Espresso Kiosk has a three-minute preparation time. The shared visitor schedule and tower travel determine how much of that capacity the room can actually use.
