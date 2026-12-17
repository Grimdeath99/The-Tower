# Editing the 32 hotel designs

[Day gallery](hotel-gallery.png) · [Night and service gallery](hotel-night.png) · [Room IDs and layouts](../vd_hotel/Vertical_District_Hotel_Catalogue.json)

1. Extract the sprite ZIP to its own folder. Find the design in the gallery, then open its matching PNG under **Assets/Rooms/Hotel**. For example, a Standard Twin uses **hotel-standard-twin.png**.
2. Keep the original file. Edit a copy using a pixel editor. Preserve the transparency, dimensions and positions of the frames.
3. Put your edited file inside the matching **Assets/Rooms/Hotel** folder beside **VerticalDistrict.exe**. Create those folders if needed. Only copy the sheets you want to change. Restart the game and inspect that type of room. Move a replacement out of the game folder to restore the built-in version on restart.
4. To edit the source project, replace the matching PNG under **Assets/Rooms/Hotel** and let Godot reimport it. The JSON is reference data for these sheets. Game balance changes in the source catalogue require rebuilding the game.

## Sheet layout

Read from the top of each sheet. Each frame is 27 pixels per bay minus 3 pixels wide. A one-storey frame is 56 pixels high. A two-storey frame is 120 pixels high with the lower level starting at y = 64.

| Row | Guest room or suite | Service facility |
|---|---|---|
| 1 | Prepared, day | Idle, day |
| 2 | Prepared, night | Idle, night |
| 3 | Reserved | Working frame 1 |
| 4 | Occupied, day | Working frame 2 |
| 5 | Occupied, night | Working frame 3 |
| 6 | Dirty | Working frame 4 |
| 7 | Cleaning | No seventh row |

Keep guests and workers out of the sheets. The game places them over the furniture. Leave the Sky Suite opening clear from x = 25 through x = 78 on the upper floor. Keep the private stairs aligned across both levels in the Duplex, Presidential and Seven-Star Sky suites.
