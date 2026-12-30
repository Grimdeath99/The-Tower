# Editing room sprites

All 736 room designs have an individual animation sheet. The editable pack includes the interiors, transparent animation layers and an offline browser. Extract the ZIP, open **Assets/Rooms/index.html**, search for a room and choose a state. Switch to the isolated layer to see which pixels move.

![An office, a legacy shop and a café from vacancy or closing through the morning rush](sprite-tower.png)

## Room animations

Open **Assets/Rooms/Motion** and find the PNG named for the room ID. Each row has six frames, read left to right. The cell width is 27 pixels per bay minus 3. The height is 64 pixels per floor minus 8. Keep the transparent parts clear for furniture and the people drawn by the game.

| Row | State | Frames per second | First frame in frames.json |
| --- | --- | ---: | --- |
| 1 | Some people | 4 | `motion-some-0` |
| 2 | Busy | 6 | `motion-busy-0` |
| 3 | Closed | 2 | `motion-closed-0` |
| 4 | Construction | 6 | `motion-construction-0` |
| 5 | Vacant | 3 | `motion-vacant-0` |

Only the 233 designs that support vacancy have a fifth row. The 3,177 loops contain 19,062 frames. The tower and inspector share the same playback clock. Nearby rooms start at different points in the loop. Pausing holds the current frame. Reduced motion shows a still frame. A room that opens immediately after purchase gets a brief installation animation without changing its opening time.

To regenerate these sheets from source, run `dotnet run --project tools/RoomMotionCatalog -c Release` followed by `node tools/draw-room-motion.cjs` from the project root. The generator replaces the motion PNGs, updates the frame index and Windows export list, and checks for blank frames, repeated frames and duplicate loops. Back up hand edits first. Reimport the PNGs in Godot.

## Local and Worldwide rooms

Each of the 450 themed designs has a base image in **Assets/Rooms/Local** and a matching animation sheet in **Assets/Rooms/Motion**. Look up the room ID in **Data/local-rooms.json** to find both PNGs. The art follows the room's origin, so a Seoul design uses the same interior in Seoul and abroad. The build card, inspector and tower share the `day-0` base frame.

Keep the height at 56 pixels. Multiply the width in bays by 27 and subtract 3 for the width in pixels. Leave room for people along the floor line at y = 53. Desks align with the monitors, dining tables start at x = 66 and beds occupy the rightmost bays. The game draws visitors, assembly effects, plaques, service carts and lighting separately.

To rebuild every themed PNG, its frame index and the Windows export list from the palette and scene definitions, run `node tools/draw-local-rooms.cjs --gallery` with Node.js 24 from the project root. This overwrites manual edits to local PNGs. The optional gallery flag writes labeled preview sheets to **artifacts**, with up to 18 interiors per page. For example, **local-tokyo.png** shows the earlier Tokyo collection and **local-tokyo-2.png** starts the new designs. Reimport the sprites in Godot after editing.

## Shopper animation

The nine stores with placement variants share the same shopper animation in the tower and room inspector. Keep people out of the store sheets. `TowerCanvas.Shopping.cs` uses each visitor’s activity, the space left in the aisle and the room clock to choose a position and pose. `TowerCanvas.People.cs` caches four gesture frames per outfit, including the items and payment card. The walking frames come from the resident walk sheet.

The back wall and television draw first. Shoppers and cashiers stand behind the transparent foreground sheet, followed by customers at the till and in line. Run `node tools/draw-shop-foregrounds.cjs` after changing any store sheet. It extracts the front edges of the fixtures for every design in both widths. The two mask files in `tools` specify the rectangles to update if a counter or table moves. Cashiers use assigned staffing and register activity. Their idle, scanner and bag gestures live in `TowerCanvas.ShopClerks.cs`.

Run Godot with `-- --construction-smoke --shops-smoke` to check customer placement and gestures. With a graphics renderer, `-- --construction-smoke --shop-motion-capture` records 120 frames per store at 12 fps in `.build/sports-art/preview`. It checks the number drawn on every frame against the simulation. The first 48 frames show the first arrivals. The next 36 show the store at capacity and the last 36 show busy cashiers.

Run `node tools/export-shopping.cjs` after capturing all nine stores with the Godot log at `.build/sports-art/preview/test.log`. It builds the shopper previews from the captured room portraits and observed customer counts.

## Fashion and accessories

Each row links to 20 day designs and their corresponding after-hours signs.

| Store | Day | Night | Native frame | Compact frame |
|---|---|---|---|---|
| Clothing | [Interiors](clothing-stores.png) | [Shutters](clothing-shutters.png) | 267 × 56 | 159 × 56 |
| Shoes | [Interiors](shoes-stores.png) | [Shutters](shoes-shutters.png) | 267 × 56 | 159 × 56 |
| Children's Clothing | [Interiors](kids-stores.png) | [Shutters](kids-shutters.png) | 213 × 56 | 159 × 56 |
| Bags & Luggage | [Interiors](bags-stores.png) | [Shutters](bags-shutters.png) | 213 × 56 | 159 × 56 |

Run `node tools/draw-fashion.cjs` from the project root to rebuild all four store sheets, their foregrounds and the galleries. Edit the 13 × 9 emblems in `tools/fashion-brands.cjs`. The placement of tables, benches, plinths and registers is shared with the foreground masks in `tools/fashion-layout.cjs`. Keep the logo centered 23 pixels from the right edge at y = 15 in both widths.

## Computer Store

[Browse the 20 interiors](computer-stores.png) and [compare the illuminated logos](computer-shutters.png). The 13 × 9 mark on the fascia repeats above the two registers and appears at triple size on the shutters. The monitor arrangements include dual displays, speakers and illuminated tower cases.

Run `node tools/draw-computer-store.cjs` to rebuild the day and night artwork, foreground masks and galleries. `Assets/Rooms/Shops/computer-store.png` contains 267 × 56 frames for ten bays and 213 × 56 frames for older eight-bay stores. The foreground sheet restores the demo desk, laptop benches and the checkout counter in front of the shoppers and cashiers. Screen reflections and register lights use `tools/room-motion-standard.cjs`.

## Sporting Goods Store

[Browse the 20 interiors](sporting-goods-stores.png) and [compare the illuminated logos](sporting-goods-shutters.png). **Assets/Rooms/Shops/sporting-goods.png** holds four groups of five rows, each with four designs per row. The first two groups show open and closed stores at 267 × 56 pixels. The next two show compact stores at 213 × 56. Compact cells leave 54 transparent pixels on the right.

The 13 × 9 brand mark on the sign also appears at checkout. Keep the 39 × 27 version centered at y = 14 on the closed panel. A full-size store has three 32-pixel shutters on each side. Compact stores have two 35-pixel shutters per side. Both roller sprites start at y = 1120 on the sheet.

Run `node tools/draw-sporting-goods.cjs` to rebuild the store sheet and galleries. `tools/shop-sprites.cjs` supplies the common door, logo stamping, shutter panels and sheet layout. The display reflections and checkout effects use `tools/room-motion-standard.cjs`.

## Video Game Store

[Browse the 20 interiors](video-game-stores.png) and [compare the closed signs](video-game-shutters.png). The full-size store is 213 × 56 pixels. Older six-bay stores use 159 × 56 frames. **Assets/Rooms/Shops/video-games.png** has four columns and four groups of five rows. Read each group from left to right, starting at design 0. The groups are open, closed, compact open and compact closed. Keep unused pixels to the right of each compact frame transparent.

Each brand has a two-color 13 × 9 pixel logo. Use it at native size on the overhead sign and checkout wall. Triple it to 39 × 27 on the closed panel. Line up two shutters on each side and extend the lower rail to the last row, including over the left door. Both moving shutters start at y = 1120 on the sheet.

Run `node tools/draw-video-games.cjs` from the project root to rebuild the interiors, logos, shutters and galleries. The demo screen and checkout effects use the shared six-frame motion pipeline in `tools/room-motion-standard.cjs`. The game loads the finished PNGs.

## Electronics Store

[Browse the 20 showrooms](electronics-stores.png). **Assets/Rooms/Shops/electronics.png** holds four groups of four rows. Each row has five designs, read from left to right. The groups are open, closed, compact open and compact closed. The full interiors measure 321 × 56 pixels. Compact interiors measure 213 × 56 pixels. Keep the remaining width transparent in compact cells.

The first bay includes the angled glass entrance and mat. Display islands and shoppers leave this area clear. The till stays at the right edge. Each open frame contains the first TV image at pixel (25, 17). Three additional 32 × 18 screen frames per design occupy the two rows starting at y = 896. The frame index uses `screen-{design}-{phase}` with designs 0–19 and phases 1–3. Both sizes share the screen frames.

[Compare the 20 logos after closing](electronics-shutters.png). Match the 11 × 7 logo on the overhead sign and till to the 33 × 21 emblem on the ribbed center panel. The four spotlights illuminate the logo above the red CLOSED plaque. At y = 936, `roller` measures 321 × 44 pixels and `compact-roller` measures 213 × 44. The standard store has three 37-pixel shutters on each side of a 99-pixel logo panel. The compact store has two 33-pixel shutters on each side of an 81-pixel panel. Center the overhead sign and logo on the same axis. The animation reveals the sprite from the bottom and fades in the illuminated artwork once the lower rails reach the floor.

## Convenience Store

[Browse the 20 storefronts](convenience-stores.png). The sheet at **Assets/Rooms/Shops/convenience.png** has four columns. Each group of five rows contains 20 designs, read from left to right. The groups show open stores, closed stores, open compact stores and closed compact stores. Use **Assets/Rooms/frames.json** to locate individual frames under `shop`. The sign stays visible in [all 20 closed designs](convenience-shutters.png). At y = 1120, `roller` measures 213 × 44 pixels and `compact-roller` measures 105 × 44.

New stores measure 213 × 56 pixels. Compact stores in older saves use their own 105 × 56 artwork. Keep the empty space to the right of each compact frame transparent. The first 27 pixels contain the recessed side entrance and mat. Keep this space clear of display islands. Shoppers and animated receipts appear during play.

For all four stores, the top 12 pixels hold the fascia. The shutter spans the entire width from (0, 12) to the last row at y = 55. Keep the shutter opaque across the left doorway, mat and floor. Match the edges and bottom rail in the moving and closed frames so the signs can light up without a jump.

## Change a room in the Windows game

1. Extract the companion sprite ZIP into its own folder. Open **Assets/Rooms/index.html** to browse the sheets offline. Search for a room, select a frame and open its PNG.
2. Keep the original as a backup. Edit the PNG with a pixel editor. Keep the canvas dimensions, frame positions and transparency. Save without resampling.
3. Copy the edited sheet into the matching path beside **VerticalDistrict.exe**. For example, put the standard office sheet in **Assets/Rooms/Classic/office.png** inside the game folder. You only need the sheets you change.
4. Restart the game and use **Inspect room** to see the interior. Move the replacement file out of that folder and restart to restore the packaged art. Save files do not contain the pictures.

If a replacement has the wrong dimensions or cannot be decoded, the game uses the packaged sheet. The game reads the original layout index from its PCK. The editable pack includes a copy for reference.

## Edit in Godot

The source project uses **Assets/Rooms** directly. Save the PNG in place, let Godot reimport it and restart play. Use lossless import, nearest filtering and no mipmaps. The room artwork needs no C# rebuild. A Windows export includes the imported sheets and **frames.json**.

## Find the right frame

| Sheet folder | Contents |
| --- | --- |
| Classic | Original office, hotel, utilities, parking, terminal and lobby sections |
| Motion | One sheet per room with four or five six-frame animations |
| Local | 90 cutaways per country, with ten designs in each of nine categories |
| Hotel | 16 guest rooms, 8 suites and 8 hotel facilities |
| Homes, Shops and Dining | Housing layouts, retail interiors, restaurants and cafés |
| Offices, Services and Leisure | Catalogue previews, tower interiors, fitting work and activity frames |
| Decor and Furnishings | Decor rooms, furniture, signs, fixtures and powered variants |
| Transit | Local subway stations, train doors, riders and station displays |
| Props | Shutters, notices, cleanup equipment, meals, register effects, parked vehicles and cinema frames |

In **frames.json**, look up the room ID, then its frame name. Each frame lists the sheet number, left edge, top edge, width and height in that order. Sheet numbers start at zero. Pixel coordinates start in the upper left.

## Escalator overlays

Each escalator row has eight animation frames at 12 frames per second. Each frame has a background layer for the moving steps and a foreground layer for red handrails, glass and direction lights. Align the two layers at the same origin. Keep 24 pixels above the highest landing for the rail and end caps.

| Sheet under Assets/Cutaway | Run | Full PNG | Layer |
| --- | --- | --- | --- |
| `escalator-side.png` | 3 × 1 | 1296 × 176 | 81 × 88 |
| `escalator.png` | 3 × 1 | 1296 × 88 | 81 × 88 |
| `escalator-2.png` | 3 × 2 | 1296 × 152 | 81 × 152 |
| `escalator-3.png` | 3 × 3 | 1296 × 216 | 81 × 216 |
| `escalator-narrow.png` | Legacy 1 × 1 | 432 × 88 | 27 × 88 |

The [side view](escalator-side.png) uses the first row for even lower floors and the second for odd ones. The near belt rises and the far belt descends. Old one-bay links fit the side view into their original width.

The front view applies only when all bays of the lower landing are inside a lobby. The left lane runs up and the right lane runs down. Riders face away on the way up and toward the viewer on the way down. The multilevel sprites span the [whole lobby](LOBBY_CONSTRUCTION.md#escalators-in-a-tall-lobby). Pausing freezes the moving treads. Arrows stay visible with motion disabled.

The same front views serve [Sky Lobbies](SKY_TRANSFERS.md#place-transport-inside-a-sky-lobby). A completed two- or three-storey run uses the lobby's actual base level for its sprite and rider positions.

## Stair overlays

The [public stairs](FEATURES.md#transport-through-any-room) use separate transparent PNGs under **Assets/Cutaway**. Edit them in the Godot source project. Keep the stair art out of the room sheets so the same stairs can cross any furnished interior.

| Sheet | Run | Full PNG | Each layer |
| --- | --- | --- | --- |
| `stairs.png` | One flight | 162 × 84 | 81 × 84 |
| `stairs-2.png` | Double lobby | 162 × 148 | 81 × 148 |
| `stairs-3.png` | Triple lobby | 162 × 212 | 81 × 212 |

Each sheet contains two side-by-side layers. The left half draws behind the people and the right half draws the foreground rails. Align both halves at the same origin. The 81-pixel width spans three bays. Allow 64 pixels per level plus 20 pixels at the top for the upper railing. Keep the gaps between flights transparent so the room, furniture and occupants remain visible.

## Subway Concourse

[Compare the ten stations](subway-gallery.png) · [Tokyo service levels](subway-tokyo.png)

The **Transit** folder has six PNG sheets. Check the 463 names under **subway** in the frame index. Use the same dimensions and leave transparent areas clear for moving trains and passengers.

| Sheet | Contents |
|---|---|
| subway.png | Each city’s 645 × 184 hall, platform foreground and stair handrails |
| subway-2.png | The compact station in older saves |
| subway-3.png | 1,008 × 38 train strips with closed and open doors, lit windows and riders |
| subway-4.png | Platform countdown and arrival messages |
| subway-5.png | Sixteen commuters facing both directions with walking and waiting poses |
| subway-6.png | Sliding doors, platform gates, machine lights, seated and phone poses, and the ten closed interiors |

The stopped train starts 182 pixels left of the station. Its first visible door is centered at x = 14. The other doors repeat every 56 pixels. Train and platform doors use four matching positions. The floor lines are at y = 49, 113 and 177. Keep those heights to align the people and steps.

## Small Decor rooms

[View all 18 designs](decor-small-gallery.png). Each has one PNG under **Assets/Rooms/Decor** named after the room ID, such as **bonsai-nook.png** or **fern-bench.png**. The origin is at the top left. Keep hard pixel edges and use nearest-neighbor scaling.

| Top pixel | Contents |
|---:|---|
| 0, 48, 96 | Four frames per row at 40 × 48 or 80 × 48 pixels. The three rows show Quiet, Some people and Busy for the catalogue and preview. |
| 144 | Unlit and shuttered previews, followed by the unlit tower interior. |
| 200 | Four empty tower interiors fitted to the game grid. These are 24 × 56 or 51 × 56 pixels. |

**small-works.png** contains four construction frames and the locked shutters for each width. **small-visitors.png** has 17 looks per row with 14 × 25 pixel cells. The first four rows are standing poses and the next four are seated. Standing markers anchor the feet and seated markers anchor the hips. The tower draws people only after they arrive. Edit the preview rows separately if you change the furniture layout.

## Modern Cinema

![Fit-out crew installing the auditorium](cinema-construction.png)

The **Leisure** folder contains separate sheets for the auditorium, construction, viewers and films. The game places the spectators and projected film over the room. Keep the projector opening, balcony and seating rows aligned when you edit them.

| File | Layout | How the game uses it |
| --- | --- | --- |
| `multiplex-cinema.png` | 429 × 184 pixels per cell, 8 across | The room has 118 indexed cells, including previews and interiors with zero, one or two staff. Leave the live seats empty for ticket holders. Closing frames 0–15 draw the curtains. Frames 16–31 keep them closed and cycle the safety lights. |
| `cinema-construction.png` | 429 × 184, 8 across and 6 down | Frames 0–47 run once during installation. Frame 16 doubles as the reduced-motion sprite. The live and preview sequences use the same cells. |
| `cinema-audience.png` | 9 × 12 per person | Each of 17 looks has 12 poses. Preserve the transparent background and bottom-center anchor. |
| `cinema-films-1.png` through `cinema-films-5.png` | 74 × 117, 24 across and 20 down | Each film uses two consecutive rows, 48 frames at eight frames per second. The projected picture starts 12 pixels from the left and 43 from the top. Preserve the transparent edges. |
| `multiplex-cinema-2.png` | 159 × 120 per cell | Older 6 × 2 rooms use `legacy-tower-` frames. The separate Screening Room uses `Classic/cinema.png`. |

[Full audience](cinema.png) · [After closing](cinema-closed.png) · [Film gallery](cinema-films.png)

## Hotel rooms, suites and services

[View all 32 designs](hotel-gallery.png) · [See the occupied and working frames](hotel-night.png)

Choose **Hotel** in the sprite browser. The group contains 16 guest rooms, 8 suites and 8 hotel facilities. Each design has its own sheet under **Assets/Rooms/Hotel**. For example, edit **hotel-standard-double.png** or **hotel-standard-twin.png** to change their different bed layouts. Each of those sheets is 78 × 392 pixels, with seven frames stacked vertically. The original Hotel Room still uses **Classic/hotel-room.png**.

Select **Stay cycle** to compare prepared, occupied and turnover frames in sheet order. Use the frame slider or **Frame key** to hold a particular state. These changes follow bookings, the clock and cleaning progress in the game.

| Rows from top | Guest rooms and suites | Hotel services |
| --- | --- | --- |
| 1–2 | `day-0` and `night-0` show the prepared interior. The first row is also the Build card. | The same names show idle equipment. |
| 3 | `reserved` keeps the bed ready. The night view uses the prepared night frame. | `work-0` begins a four-frame sequence. |
| 4–5 | `stay-day` and `stay-night` include personal luggage even while guests are away. | `work-1` and `work-2` show service activity. |
| 6 | `dirty` shows used linen until a cleaner has reached the room and started work. | `work-3` completes the sequence. |
| 7 | `turnover` shows the second half of a cleaning job. | The service sheet ends at row 6. |

A cell is **27 pixels per tower bay minus 3 pixels** wide. Single-floor cells are 56 pixels high. Two-floor cells are 120 pixels high with the lower level starting at y = 64. Keep the Duplex, Presidential and Seven-Star Sky Suite stairs aligned across both levels. Leave the Sky Suite opening clear above the salon from x = 25 through x = 78. Keep people out of the sheet. The game places guests, desk staff and visiting workers over the artwork.

## Standard Office

![Twenty Standard Offices with a shared modern glass wall](standard-offices.png)

All 20 variations use six floor-to-ceiling glass panels. Move the construction preview five bays horizontally to advance one layout. Each floor offsets the starting layout by seven places. The game uses the office position to keep the appearance stable on reload. Existing offices also receive the new look.

Open **Classic/office.png** in a pixel editor. The sheet is 528 × 336 pixels. Each cell is 132 × 56 pixels. The first five rows run from **day-0** to **day-19**, left to right. The last row contains four shared vacant interiors. Each one keeps the window blinds of its column. Editing a vacant cell changes all five offices above it. Older 132 × 336 office replacements need to be transferred into this new sheet.

| Column | Desk arrangement | Workers face from left to right |
| --- | --- | --- |
| 1 | Row | Left, left, left, left |
| 2 | Pairs | Right, left, right, left |
| 3 | Back to back | Left, right, left, right |
| 4 | Inward | Right, right, left, left |

Keep the four workstations 32 pixels apart. For the first workstation, the seated worker is at x = 26 when facing left or x = 10 when facing right. The corresponding 11 × 6 monitor begins at x = 11 or x = 14 and y = 28. Leave the screen dark in the PNG. The game lights it when someone types. Draw all furniture in the sheet and leave people and signs to the game.

## Broadcast Office

![The five glass Broadcast Offices in the tower and the Build menu](broadcast-offices.png)

Look for **Broadcast Office** in the sprite browser. The room ID is **office-media-duplex**. Both sheets use the same five columns from left to right — Newsroom, Weather, Sports, Finance and World Desk. The final column uses **world** in frame names.

| File in Offices | Sheet size | Cell size | Rows from the top |
| --- | --- | --- | --- |
| office-media-duplex-2.png | 1,335 × 840 | 267 × 120 | Construction, vacant, closed, four live frames |
| office-media-duplex.png | 2,000 × 1,728 | 400 × 96 | Four construction frames, vacant, closed, four quiet, four partly staffed, four fully staffed |

Use **tower-weather-quiet-0** to find the first Weather frame in the tower. Keep permanent employees out of the tower sheet. The simulation draws up to 35 people, leaving the lower right studio clear for the camera and desk. The menu sheet includes sample employees. In both sheets, preserve the window frames and floor heights across all four phases so only the equipment and activity move.

These sheets are five times as wide as the previous single-column sheets. To adapt a custom replacement, copy its cells into the desired column of the new sheet. Running the room test with **--broadcast-office-captures** in graphical mode saves the comparison and a test tower to **artifacts**.

## Ten layouts per office

The other 23 office types each have ten layouts with matching modern window panels. In the offline sprite browser, select **Offices** and search by name or room ID. The browser opens on **Software Office** by default. Choose **Layout** 01–10 to compare the same state and animation frame across layouts. You can also switch while **Play** is running.

Each layout has 25 frames. Use **Sequence** to choose a state or **Frame key** to jump to a specific frame.

| Artwork | Four frames each, numbered 0–3 | One frame each, numbered 0 |
| --- | --- | --- |
| Tower interior (`tower`) | `quiet` | `construction`, `vacant`, `closed` |
| Build menu (`catalog`) | `construction`, `quiet`, `some`, `busy` | `vacant`, `closed` |

The tower uses the `quiet` interior at every staffing level and draws actual employees separately. Keep workstations aligned with the employee positions across all ten layouts. Menu frames include sample employees.

### Updating a replacement pack

The old single-layout packs for these 23 offices need the new filenames and cell positions. Start with the current sheets and copy your art into each matching cell. Open the PNG link below the preview and use **Top left** and **Frame** to locate the cell. Animation frames can span several sheets. For example, Software Office layout 01 uses these files under **Assets/Rooms/Offices**.

| Frame key | PNG | Top left | Cell size |
| --- | --- | --- | --- |
| `catalog-01-busy-0` | office-software.png | 0, 0 | 440 × 48 |
| `tower-01-quiet-0` | office-software-2.png | 0, 0 | 294 × 56 |
| `tower-01-quiet-1` | office-software-3.png | 0, 0 | 294 × 56 |
| `tower-01-quiet-2` | office-software-3.png | 0, 280 | 294 × 56 |

## Other frame types

**catalog** frames are menu illustrations. **tower** frames are gameplay interiors. Some designs use both sizes so that signs and furnishings stay readable at different scales. The controller places live occupants and selects frames according to the clock, room state and staff. It also layers shutters, changing signs and equipment over the interior. The title screen has separate decorative artwork in **Assets/Cutaway**.

## Verification

The room scene check loads every sheet, validates each rectangle, builds each room and checks both its preview and live artwork. It also tests independent locker doors, 216 hotel frames and the day and night positions of 70 hotel guests. Run **tools/verify.ps1** for the full check or launch the game with **--construction-smoke --rooms-smoke** after the Godot argument separator. The exported build repeats the room test.
