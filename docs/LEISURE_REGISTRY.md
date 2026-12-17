# Leisure registry

[Leisure guide](LEISURE.md)

All 24 venues use the same embedded catalogue (`vd_leisure/catalogue.json`) in Godot and in the headless simulator. Construction, saves and favourites use the room ID. The import aliases follow the venue names in lower case with underscores. Only Leisure imports use those aliases.

**Cinema and Screening Room** have different schedules and footprints. The Leisure alias `cinema` resolves to `multiplex-cinema`, a 16-bay, three-level Cinema that seats 230. An existing 6 × 2 Cinema keeps its original footprint and cutaway. Existing towers keep `cinema` for their eight-bay, single-level Screening Room with 16 seats, the selected film and the owner's asking price. The separate Event Hall also keeps its original operation.

## Defaults

Footprints give bays × levels, starting at the bottom left. Venue cards use 40 × 48 pixels per module except the modern Cinema, which reuses its native 429 × 184 tower proportions. The guest count excludes staff. Hours are local and 24:00 means midnight. Visit and reset durations are in game minutes. A **2+** session needs two eligible people. Other sessions can start with one guest.

All prices are in dollars. Tickets are per admission. Daily upkeep excludes payroll and utilities. The daily wage follows the Screening Room rate of $60 per assigned staff member. Noise uses the original Screening Room’s value of 10 as a reference. These relative ratings apply while guests are inside. Distance and insulation reduce its effect on neighbours.

### Fitness

| Venue | Import alias | Room ID | Rank | Bays × levels | Guests / staff | Hours | Entry | Visit + reset | Ticket | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---|:---:|---:|---:|---:|---:|
| Cardio Club | `cardio_club` | `cardio-club` | 1 | 4 × 1 | 4 / 1 | 06:00–22:00 | Walk-in | 30 + 5 | $8 | $1,350 | $60 | 5 |
| Yoga Studio | `yoga_studio` | `yoga-studio` | 1 | 4 × 1 | 5 / 1 | 07:00–21:00 | Session | 45 + 15 | $10 | $1,150 | $60 | 2 |
| Cycling Studio | `cycling_studio` | `cycling-studio` | 2 | 5 × 1 | 5 / 1 | 07:00–21:00 | Session | 40 + 20 | $14 | $2,400 | $95 | 7 |
| Strength Gym | `strength_gym` | `strength-gym` | 2 | 5 × 1 | 6 / 2 | 06:00–23:00 | Walk-in | 50 + 5 | $13 | $2,900 | $115 | 8 |
| Climbing Gym | `climbing_gym` | `climbing-gym` | 3 | 5 × 2 | 5 / 2 | 09:00–22:00 | Walk-in | 45 + 10 | $21 | $5,300 | $145 | 7 |
| Badminton Court | `badminton_court` | `badminton-court` | 3 | 6 × 2 | 4 / 1 | 08:00–22:00 | Session 2+ | 50 + 10 | $17 | $4,200 | $85 | 6 |

### Games

| Venue | Import alias | Room ID | Rank | Bays × levels | Guests / staff | Hours | Entry | Visit + reset | Ticket | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---|:---:|---:|---:|---:|---:|
| Video Arcade | `video_arcade` | `video-arcade` | 1 | 4 × 1 | 4 / 1 | 09:00–23:00 | Walk-in | 20 + 2 | $6 | $1,500 | $75 | 8 |
| Board Game Room | `board_game_room` | `board-game-room` | 1 | 4 × 1 | 4 / 1 | 10:00–22:00 | Session 2+ | 50 + 10 | $9 | $950 | $39 | 3 |
| Billiards Hall | `billiards_hall` | `billiards-hall` | 2 | 5 × 1 | 6 / 1 | 11:00–24:00 | Walk-in | 45 + 5 | $12 | $2,200 | $68 | 5 |
| Rhythm Arcade | `rhythm_arcade` | `rhythm-arcade` | 2 | 5 × 1 | 3 / 1 | 10:00–23:00 | Walk-in | 15 + 3 | $9 | $2,350 | $80 | 11 |
| Bowling Club | `bowling_club` | `bowling-club` | 3 | 6 × 1 | 4 / 2 | 10:00–24:00 | Session | 50 + 10 | $17 | $4,050 | $112 | 9 |
| Esports Arena | `esports_arena` | `esports-arena` | 5 | 7 × 2 | 6 / 3 | 12:00–24:00 | Session 2+ | 75 + 15 | $28 | $7,300 | $190 | 10 |

### Shows

| Venue | Import alias | Room ID | Rank | Bays × levels | Guests / staff | Hours | Entry | Visit + reset | Ticket | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---|:---:|---:|---:|---:|---:|
| Karaoke Room | `karaoke_room` | `karaoke-room` | 1 | 3 × 1 | 3 / 1 | 11:00–24:00 | Session | 30 + 10 | $10 | $1,150 | $47 | 9 |
| Comedy Club | `comedy_club` | `comedy-club` | 2 | 4 × 1 | 6 / 1 | 12:00–24:00 | Session | 45 + 15 | $13 | $2,150 | $70 | 7 |
| Cinema | `cinema` | `multiplex-cinema` | 3 | 16 × 3 | 230 / 2 | 10:00–24:00 | Session | 100 + 20 | $16 | $5,600 | $155 | 10 |
| Jazz Club | `jazz_club` | `jazz-club` | 4 | 5 × 2 | 6 / 2 | 14:00–24:00 | Session | 60 + 15 | $24 | $5,600 | $160 | 9 |
| Playhouse | `playhouse` | `playhouse` | 5 | 7 × 2 | 12 / 3 | 12:00–24:00 | Session | 100 + 20 | $29 | $9,200 | $238 | 8 |
| Grand Concert Hall | `grand_concert_hall` | `grand-concert-hall` | 7 | 8 × 3 | 14 / 5 | 13:00–24:00 | Session | 120 + 30 | $48 | $18,100 | $420 | 12 |

### Attractions

| Venue | Import alias | Room ID | Rank | Bays × levels | Guests / staff | Hours | Entry | Visit + reset | Ticket | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---|:---:|---:|---:|---:|---:|
| Photo Studio | `photo_studio` | `photo-studio` | 1 | 3 × 1 | 2 / 1 | 08:00–22:00 | Walk-in | 10 + 2 | $5 | $880 | $33 | 2 |
| Mirror Maze | `mirror_maze` | `mirror-maze` | 2 | 5 × 1 | 5 / 1 | 10:00–22:00 | Walk-in | 25 + 5 | $11 | $2,600 | $88 | 4 |
| Mini Golf | `mini_golf` | `mini-golf` | 3 | 6 × 1 | 6 / 1 | 09:00–23:00 | Walk-in | 35 + 5 | $14 | $3,200 | $88 | 4 |
| Observation Deck | `observation_deck` | `observation-deck` | 4 | 6 × 2 | 8 / 2 | 08:00–23:00 | Walk-in | 30 + 5 | $19 | $5,500 | $137 | 3 |
| Planetarium | `planetarium` | `planetarium` | 5 | 6 × 2 | 10 / 2 | 10:00–22:00 | Session | 45 + 15 | $24 | $7,600 | $175 | 4 |
| Indoor Sky Wheel | `indoor_sky_wheel` | `indoor-sky-wheel` | 6 | 8 × 3 | 8 / 3 | 10:00–23:00 | Session | 15 + 5 | $25 | $12,800 | $310 | 7 |
