# Subway Concourse

[Tokyo in play](subway-game.png) · [Ten-city gallery](subway-gallery.png) · [Tokyo through the day](subway-tokyo.png) · [Player guide](FEATURES.md)

A Subway Concourse brings visitors directly into your basement. It holds **1,300 people**, costs **$150,000** and occupies **24 bays across three underground floors**. You buy the station once. The ticket hall, shops and platform are parts of the same room.

![Ginza Line station below a row of shops. The Build card and room inspector show its footprint, operating costs and station capacity.](subway-game.png)

## Inside the station

The top hall has local station signs, a street entrance, ticket machines and a small city poster. Follow the stair flights past the kiosk and fare gates on the middle level to the platform below. The staircases have short landings at the same height as the intermediate floor. Travelers can pause to check their phones, sit on a bench, or walk to a train.

Select the station to see its local name and route. Search for a station name such as **Ginza** or **Gangnam** in the Transport catalogue. Changing the city changes the signs, columns, ticket equipment, platform edges and train livery automatically. The 24 × 3 floor plan and six-car formation are game adaptations shared by all ten cities.

## Build your first station

1. Choose **New Game**, a regional start and the **transit plot** in one of the ten cities below. Look for a subway connection in the site notes. Standard games need **Rank 4**. A sandbox gives you the rank immediately. You still need the connected plot.
2. Build an open lobby on **G**. Lay matching floor spans on **B1, B2 and B3**. Reserve the same 24 consecutive bays on each floor. You can put public transport inside those bays.
3. Connect the lobby to the **lowest level** in both directions. Try a local elevator from G to B3, or stack stairs or [two-way escalators](TRANSPORT_PLACEMENT.md#building-escalators) inside the station. Click B3, B2 and B1 at the same leftmost bay to connect all three floors.
4. Choose **Build → Transport → Subway Concourse**. Click the **bottom-left bay on B3**. The room extends right and up. For example, clicking bay 7 on B3 fills bays 7–30 on B3, B2 and B1. Starting on B4 puts the ticket hall on B2.
5. Select any of the three floors to inspect the whole station. Check the entrance, route, staff and operating status. Give arrivals somewhere to go by opening nearby shops, cafés, leisure venues or public services.

The stairs shown in the station artwork are decorative. You can [build your own connections on all three decks](FEATURES.md#transport-through-multi-storey-rooms). Removing the station leaves your floor slabs and transport in place.

## Recognize your city

The game uses a fictional station on each connected plot. Each takes its name, train colors and wayfinding cues from a local route. The three-deck floor plan is shared so that the entrance and building controls work the same way across cities. The links in the table identify the real-world references.

| City | Station and line inspiration | Details to look for |
| --- | --- | --- |
| Tokyo | [Ginza · Ginza Line](https://www.tokyometro.jp/lang_en/station/line_ginza/index.html) | 銀座, orange G09 roundel, gold train, cream columns, pink seats, a striped kiosk and a Tokyo Tower poster |
| Osaka | [Umeda · Midosuji Line](https://metronine.osaka/en/article_tour/article-osakafinder-midosuji-north/) | 梅田, red bands, vaulted ceilings and pendant lights |
| Seoul | [Gangnam · Line 2](https://english.visitseoul.net/shopping/Gangnam-Station-Underground-Shopping-Center/ENP017740) | 강남, green ring signs, silver train and glass platform doors |
| Dubai | [BurJuman · Red Line](https://rta.ae/wps/portal/rta/ae/public-transport/metro-stations-map?lang=en) | Arabic sign, blue glass, curved gold ceiling and cool blue carriage |
| New York | [42 St · A train](https://www.mta.info/maps/subway-line-maps/a-line) | Blue A bullet, riveted green steel, mosaic plaques and tripod turnstiles |
| Shanghai | [Lujiazui · Line 2](https://english.shanghai.gov.cn/en-ScenicSpots/20231205/19a5f5184eca45728fd57a4d4c8efc61.html) | 陆家嘴, lime stripes, broad glass panels and brushed metal |
| Hong Kong | [Central · Tsuen Wan Line](https://www.mtr.com.hk/en/customer/services/system_map.html) | 中環, red mosaic walls, scarlet columns and a red-banded train |
| Beijing | [Tiananmen East · Line 1](https://english.beijing.gov.cn/specials/beijinglifeonthesubway/landmarksalongthesubwaylines/line1/) | 天安门东, red columns, patterned beams and gold trim |
| San Francisco | [Powell St · BART](https://www.bart.gov/sites/default/files/documents/station/HSP_POWL-station.pdf) | Yellow Line marker, concrete columns, a [sky-lit ceiling](https://www.bart.gov/news/articles/2022/news20221123), orange seats and blue doors |
| Chicago | [Washington · Blue Line](https://lapi.transitchicago.com/assets/1/6/bluett_washington.pdf) | Blue steel, white tile, red pinstripes and Loop newsstand |

![All ten local station designs with open trains at their platforms.](subway-gallery.png)

Abu Dhabi, Hawaii and Las Vegas have no subway-connected plot in this version. Choosing a central or waterfront plot in another city also leaves the station locked.

## Follow an arrival

The station normally opens at **06:00** and closes at **midnight**. Fixed upkeep is **$85 per day**. Two staff at $60 each bring the daily total to **$205**. Power, maintenance and a working public route keep the station open.

### How the station fills

Trains arrive **every ten game minutes**. Each train can bring enough visitors to fill the **1,300-person station**. Select the station to see **At station** and **Last train**. The first number counts arriving visitors walking or waiting inside the station. The second keeps the number admitted from the last train, even after they reach their destinations. If 120 people are still there when the next train arrives, it can admit at most 1,180 more.

| Local time | Service | Base requests per train | Share of eligible demand |
| --- | --- | ---: | ---: |
| Midnight to 06:00 | Closed | 0 | 0% |
| 06:00–07:00 and 21:00–midnight | Quiet | 8 | 20% |
| 07:00–10:00 and 17:00–20:00 | Rush hour | 40 | 100% |
| 10:00–11:00, 14:00–17:00 and 20:00–21:00 | Daytime | 16 | 40% |
| 11:00–14:00 | Lunch | 24 | 60% |

The game counts free places at open, reachable shops, cafés, restaurants, leisure venues and visitor services. It weights those places by each business’s demand score. A train takes the larger of the base requests and the time-adjusted demand, up to the free space in the station. For example, 2,000 free places with an average score of 80% produce 1,600 potential visits at rush hour. An empty station can take 1,300 of them.

Each arriving visitor needs a suitable, affordable destination and a working route. Full businesses, long kitchen queues, costly tickets and disconnected floors can reduce actual arrivals to zero. A visitor reserves a place at the destination and spends money there. Increasing station traffic adds pressure on your stairs, elevators and service queues.

![The train has just arrived in Tokyo. All 1,300 places are occupied and the station inspector shows the live and last train counts.](subway-full.png)

### Watch the passengers

Watch the countdown on the platform. The train slows to a stop. Its doors slide open in stages, in sync with any platform gates. Passengers get off first, then others board. The doors close before the train accelerates away. After hours, the kiosk rolls its shutter down and the gates show red crosses.

The pixel-art crowds follow the timetable. On trains carrying at least half the station capacity, extra passengers join the lines at the gates and board in waves. The sprites represent the crowd at a readable scale. Background commuters stay on the railway side and never generate extra receipts. After closing, lights dim and trains stop. Pausing freezes the animation. **Reduced motion** holds a train at the platform while the simulation keeps running.

![Tokyo after closing, at quiet and daytime service, over lunch, during rush hour and at full capacity.](subway-tokyo.png)

## Older towers

Stations built before the original three-floor expansion keep their original **8 × 1** footprint, adjacent rooms, routes and transaction history. They display a compact, static local concourse. Existing stations use demand-based arrivals automatically. Older saves show a last-train count after their first new arrival. To replace one with a full station, prepare three basement floors and a route to the lowest entrance before demolishing the old room. Every new purchase uses the full footprint.
