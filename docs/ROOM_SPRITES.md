# Editing room sprites

All 206 room types use editable PNGs. The sprite collection contains 437 sheets with 4,776 distinct cells. Some states share artwork, so the frame index has 5,893 names. The room artwork comes from Vertical District. The stacked state strips follow the layout of the reference images.

![An office, corner shop and café from vacancy or closing through the morning rush](sprite-tower.png)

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
| Homes, Shops and Dining | Housing layouts, retail interiors, restaurants and cafés |
| Offices, Services and Leisure | Catalogue previews, tower interiors, fitting work and activity frames |
| Decor and Furnishings | Decor rooms, furniture, signs, fixtures and powered variants |
| Transit | Local subway stations, train doors, riders and station displays |
| Props | Shutters, notices, cleanup equipment, meals, register effects, parked vehicles and cinema frames |

In **frames.json**, look up the room ID, then its frame name. Each frame lists the sheet number, left edge, top edge, width and height in that order. Sheet numbers start at zero. Pixel coordinates start in the upper left.

For example, **office** uses **Classic/office.png**. Its first furnished frame is **day-0** at the top of the strip. Its matching empty office, **vacant-0**, starts 56 pixels lower. Each is 132 × 56 pixels. A shared cell changes every state that points to it.

**catalog** frames are menu illustrations. **tower** frames are gameplay interiors. Some designs use both sizes so that signs and furnishings stay readable at different scales. The controller places live occupants and selects frames according to the clock, room state and staff. It also layers shutters, changing signs and equipment over the interior. The title screen has separate decorative artwork in **Assets/Cutaway**.

## Verification

The room scene check loads every sheet, validates each rectangle, builds each room and checks both its preview and live artwork. It also tests independent locker doors. Run **tools/verify.ps1** for the full check or launch the game with **--construction-smoke --rooms-smoke** after the Godot argument separator. The exported build repeats the room test.
