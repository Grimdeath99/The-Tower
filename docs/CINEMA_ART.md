# Cinema artwork and animation

[Construction](cinema-construction.png) · [Screening](cinema.png) · [Closing](cinema-closed.png) · [50 films](cinema-films.png)

## In the game

Choose **Build → Leisure → Shows → Cinema**. The crew installs a 16 × 3 auditorium over six game minutes. Once the Cinema opens, the projector runs a scheduled film for the actual audience. There are 150 seats downstairs and 80 on the balcony. The clerk and concession worker do not use guest seats.

[Installation in Godot](leisure-cinema-construction.png) · [Live audience](leisure-cinema.png) · [Preview 73 guests](leisure-cinema-audience.png) · [Preview a full house](leisure-cinema-preview.png) · [Closed preview](leisure-cinema-closed.png)

## Browse or edit the sheets

Open **Assets/Rooms/index.html** in the extracted Cinema art pack. Select **Multiplex Cinema**, choose **catalog-construction** in the sequence menu and press **Play**. Set playback to eight frames per second for construction and the films. The browser loops individual sequences for editing. In the tower, installation runs once.

| Sheet in Assets/Rooms/Leisure | Arrangement |
| --- | --- |
| [Construction](../Assets/Rooms/Leisure/cinema-construction.png) | 48 frames, each 429 × 184. Eight per row. Frame 16 is the still used with reduced motion. |
| [Auditorium](../Assets/Rooms/Leisure/multiplex-cinema.png) | Eight 429 × 184 cells per row. The `catalog-` sequences include sample crowds. Keep the seats empty in the `tower-` sequences. The curtains close at eight frames per second, then the safety lights cycle at four. |
| [Spectators](../Assets/Rooms/Leisure/cinema-audience.png) | 17 rows of 12 poses. Each guest has a transparent 9 × 12 sprite. The bottom center sits on the seat marker. |
| Film reels [1](../Assets/Rooms/Leisure/cinema-films-1.png), [2](../Assets/Rooms/Leisure/cinema-films-2.png), [3](../Assets/Rooms/Leisure/cinema-films-3.png), [4](../Assets/Rooms/Leisure/cinema-films-4.png), [5](../Assets/Rooms/Leisure/cinema-films-5.png) | Ten films per sheet. Each spans two rows of 24 frames, 74 × 117 per frame. The top left corner sits at (12, 43) in the room. Keep the transparent screen mask. |
| [Older Cinema](../Assets/Rooms/Leisure/multiplex-cinema-2.png) | The `legacy-tower-` names select art for saved 6 × 2 rooms. |

After editing, copy just the changed PNGs into **Assets/Rooms/Leisure** alongside the Windows executable, keeping the folder structure intact. Restart the game. Keep dimensions, filenames and frame positions unchanged. Move the replacement files out to restore the bundled art. The pack includes the frame index and title list in **Source** for reference.

## Programme

Each film is a six-second animated short. The projector loops it throughout a screening. Use **Preview activity** to see how the animation looks in the auditorium with 0–230 viewers.

![A still from every film](cinema-films.png)

| Reel 1 | Reel 2 | Reel 3 | Reel 4 | Reel 5 |
| --- | --- | --- | --- | --- |
| 01 Ringrunner | 11 Windward Rush | 21 Antler Valley | 31 Skies of Clover | 41 The Great Escape |
| 02 Red Dune Relay | 12 Night Patrol | 22 Snowfire Trail | 32 Lotus Rings | 42 Mischief Brew |
| 03 Beam Me Moo | 13 Titan Circuit | 23 Velvet Current | 33 Eight Arms Below | 43 Midway Miracle |
| 04 Last Sunwalk | 14 Polar Freight | 24 The Coral Courier | 34 Emberplume | 44 The Sand Voyager |
| 05 Aurora Watch | 15 Deep Beacon | 25 Rainforest Crown | 35 Amber Summit | 45 Clocktower Caper |
| 06 Neon Courier | 16 Cloud Cavalry | 26 Petal Pilot | 36 Moonlit Parade | 46 Spirit Grove |
| 07 Petal Express | 17 Pacific Cargo | 27 Sapphire Crossing | 37 The Jade Gate | 47 Jester Feast |
| 08 Bolt Canyon | 18 Reef Sentinel | 28 Midnight Sound | 38 The Sky Mill | 48 The Paper Sea |
| 09 Last Fastlane | 19 Leap at Sundown | 29 Panda's Perch | 39 Cherry Tempest | 49 Polar Show |
| 10 Sunrise Regatta | 20 Glass Choir | 30 Caravan of Suns | 40 Pearl of the Reef | 50 Crown of Embers |

## Artwork source

The built-in imagegen tool created the modern auditorium background from the supplied theater reference. The art pack preserves the original generated image in **Source/modern-cinema.png**. The game uses the finished pixel-art sprite sheets. The construction sequence, closing sequence, audience poses and 50 animated shorts were assembled as separate sprite frames.

<details>
<summary>Final auditorium image prompt</summary>

```text
Use case: stylized-concept. A new very detailed high quality pixel-art cinema cutaway for a 2D tower management game. Use the user's uploaded multi-panel image as an architectural reference for the auditorium layout and proportions, especially the bottom panel. Generate ONLY ONE full-width, full-bleed rectangular room in its OPEN, MOVIE PLAYING state. No contact sheet. No margins. EXTRA WIDE 2.33:1 aspect ratio. 1990s Japanese console pixel art with crisp deliberate chunky square pixels and a limited palette. Architecture is 2026 contemporary premium laser movie theater, not a vintage theater.
Crucial composition: direct broadside side cutaway with a little depth so we can see a lot of seats. Left 76 percent of the picture is one giant triple-height open auditorium spanning the FULL height, and the remaining right 24 percent is 3 equally high stacked public foyer stories separated by floor slabs. No people.
AUDITORIUM: at far left a tall, thin, slightly foreshortened vertical cinema screen taking 21% of the image width and 68% height, receding towards the right as in the reference. The screen shows a brilliant electric blue & coral sunset sci-fi city film scene with distant mountain silhouettes and a giant glowing peach sun. A narrow, fully opened crimson pleated curtain gathered on either side of the screen and a slim dark fascia above it. Tiny white star downlights cut into a sculpted stepped midnight blue acoustic ceiling. Beautiful vertical gray and navy acoustic fins and subtle recessed cyan strip lights. A small contemporary laser projector mounted high at the right rear of the auditorium casts a faint visible blue shaft of light toward the left screen. TWO CLEARLY DISTINCT RAKED SEATING DECKS WITH A LARGE GAP BETWEEN THEM: a long gently sloping lower stalls section with many small rows of ruby red seat backs rising from the screen toward the rear, AND an unmistakable SECOND shorter overhanging high balcony section on the right, with a second bank of many rows of red cinema armchairs high above the first. Both tiers have ample headroom, dark undersides, elegant cyan LED step lights along both separate upward-sloping edges, and each tier has its own rear exit. All seats face LEFT. Make seats smaller and more numerous than a home cinema; think 150-seat movie palace seen from side with depth.
Rightmost quarter of the picture: brightly lit, modern three-floor stacked open lobby cutaway, luminous turquoise-glass curving stair connecting its levels, modern white light boxes, a popcorn bar with a backlit contemporary bold white sans-serif sign exactly "CINEMA" on ground level, colorful backlit illustrated movie posters in a row on the middle landing, glass railings. High visual contrast with atmospheric dark auditorium. No other words. No old-fashioned ornamentation, no gilding, no chandelier. No logos, no labels, no UI elements, no watermark, no characters, no outside. Do not repeat the room vertically. All of this must form ONE contiguous extra wide cinematic pixel art room cutaway.
```

</details>
