# Vertical District · Animated locations

Choose a location when starting a district. At street level you can see the skyline, the weather and local traffic. Pan up the tower to watch the ground fall away, or down into the soil to inspect basements. **Home** returns to the tower. Pause to hold the light, clouds and water still while you move the camera.

![Tokyo Central with an occupied office selected in the morning](scenery-game.png)

## Controls

In a tower, press **P** and choose **Settings → Backgrounds**. Changes preview on the paused district. Choose **Apply** to keep them across launches, **Cancel** to discard edits or **Reset Category** to restore the page defaults. [Settings and accessibility](SETTINGS.md) covers the other pages.

| Option | What changes |
|---|---|
| High, the default | Full cloud layers, storm detail, reflections, local road and water traffic, foliage motion and heat shimmer where applicable. |
| Medium | Lighter traffic, smaller reflection distortions, fewer storm clouds and no heat shimmer. |
| Low | One cloud layer, fewer trees and road vehicles, simple water and daylight. Omits light halos, rain streaks, boats, birds and stars. |
| Ambient animation | Switch off to freeze drifting clouds and ripples and remove moving traffic, birds, sign pulses, rain streaks and swaying leaves. |
| Background parallax | Switch off to keep distant scenery centered as you pan sideways. The shoreline still follows the ground. |
| Decorative weather | Switch off to hold cloud coverage steady throughout the day. |
| Interface & Accessibility → Reduced motion | Overrides ambient movement and parallax. Sunlight, dusk, sky colours and city lights continue to show game time. |

All three background switches start on. **Visible water or transport in the scenery grants no building rights.** Functional docks and boat arrivals still require an eligible Hawaii waterfront site. Subway access follows the existing network and plot rules. Decorative boats, buses and taxis have no passengers, income or routing cost.

## Hong Kong and Victoria Harbour

![Hong Kong in the rain at midday and with harbour reflections at night](scenery-hong-kong.png)

Look west across the harbour. From the left, follow Wan Chai’s gold pyramid to the Bank of China Tower’s twin masts, then the silver fins of Two IFC. The shorter [One IFC](https://www.skyscrapercenter.com/building/id/1470) shares its podium. Across the channel in West Kowloon, the tallest tower stands beside the [M+ museum](https://www.mplus.org.hk/en/the-building/facts-stats/). This panorama brings the two shores closer together so all four landmarks fit around the player’s tower.

The four bands on **Central Plaza** tell game time. At 18:00 they all turn red. At 18:15 the top band goes white, followed by one more band each quarter hour. At 19:00 all four are white. The hourly colours cycle through red, white, violet, yellow, pink and green. The display ends after one minute of red at 06:00. Pause to read the bands. The game follows [Central Plaza’s Lightime clock](https://www.hko.gov.hk/tc/gts/time/hktime_CentralPlaza.htm) and omits the pre-change flashes.

![The four Hong Kong landmark sprites on the same baseline, at 60 pixels per 100 metres](scenery-hong-kong-scale.png)

The [published architectural heights](https://www.skyscrapercenter.com/city/hong-kong) set the proportions. Each elevation uses the same scale of 0.6 art pixels per metre, rounded once at each level. The diagram shows the sprites at three times their native size. Viewing angles, some intermediate setbacks and Central Plaza’s projected width are estimates.

| Landmark | Height | Art pixels | Details to look for |
|---|---:|---:|---|
| Central Plaza | 373.9 m | 224 | [Triangular plan and clipped corners](https://www.arup.com/globalassets/downloads/arup-journal/the-arup-journal-1993-issue-4.pdf#page=17), gold glass, stepped pyramid and illuminated mast. |
| Bank of China Tower | 367.4 m | 220 | [52 m square module](https://www.pcf-p.com/projects/bank-of-china-tower/), diagonal braces, [315 m glass roof and twin masts](https://www.bochk.com/en/aboutus/corpprofile/boctower.html). |
| Two International Finance Centre | 412 m | 247 | [57 m plan narrowing to about 39 m](https://global.ctbuh.org/resources/papers/download/1717-two-international-finance-centre.pdf#page=2), paired setbacks and a [bright crown](https://ifc.com.hk/en/office/one-two-ifc/). |
| International Commerce Centre | 484 m | 290 | [57 m office floors](https://hkie.org.hk/hkietransactions/upload/2024-06-11/THIE-2023-0042.pdf#page=12), [recessed corners and a flared base](https://www.kpf.com/project/international-commerce-centre), with an original wave pattern on the lights. |

Rebuild the two game textures with `node tools/scenery/build.cjs hong-kong`. Run `node tools/scenery/hong-kong-guide.cjs` to check the four heights, widths at 150 metres and clock bands, then regenerate the scale drawing.

## Golden Gate Bridge and San Francisco Bay

![The Golden Gate Bridge from the Pacific at midday and night, with Marin on the left and San Francisco on the right](scenery-bay.png)

Look east into the bay. On the left, the Marin cliffs drop to the little white station at [Lime Point](https://www.history.uscg.mil/Browse-by-Topic/Assets/Land/All/Article/1955926/lime-point-light/). Follow the orange deck across the channel to the [arch over Fort Point](https://www.goldengate.org/exhibits/fort-point-arch/). Behind the span, look for [Angel Island](https://www.parks.ca.gov/?page_id=1313), the [Alcatraz lighthouse](https://www.nps.gov/places/21-alcatraz-lighthouse.htm) and [Coit Tower](https://sfrecpark.org/Facilities/Facility/Details/Coit-Tower-290) on Telegraph Hill. The distant shoreline is compressed to fit beside your tower.

On **High** with ambient animation enabled, sails cross the inner bay while a ferry crosses in front of the bridge. Watch the water break around the piers. After sunset, the cables, lamps and towers cast rippled reflections. Pause to freeze the traffic and water together.

![Scale drawing of equal 746-foot towers, the 4,200-foot main span, two 1,125-foot side spans and 470 feet of main cable sag](scenery-golden-gate.png)

The [bridge district’s dimensions](https://www.goldengate.org/bridge/history-research/statistics-data/design-construction-stats/) set one scale of 0.13 art pixels per foot along the span and up the towers. The main span measures 546 pixels, each side span 146 and each tower 97 from water to saddle. Suspenders follow 50-foot intervals. The [470-foot cable sag](https://www.usni.org/magazines/proceedings/1935/april/golden-gate-and-san-francisco-bay-bridges) brings the cable close to the roadway at the center. Cars follow the shallow rise shown in the [engineering elevation](https://www.goldengate.org/assets/1/25/2025-0626-bocomm-no8-seismicpresentation.pdf#page=4). The drawing separates the two tower legs slightly for visibility. The side cable curves, tiny fittings and traffic are approximate.

The bridge and cliffs are in `tools/scenery/golden-gate.cjs` and `golden-gate-shore.cjs`. The far shore uses `nature.cjs`, `alcatraz.cjs` and `sf-waterfront.cjs`. The two water surfaces meet at the tower bases in `Assets/Scenery/district.gdshader`. Rebuild with `node tools/scenery/build.cjs san-francisco`. Run `node tools/scenery/golden-gate-guide.cjs` to check the deck and tower geometry and refresh the scale diagram.

## Midtown from Queens

![Midtown from across the East River at midday and night](scenery-new-york.png)

The **Empire State Building** is on the left. Follow its [limestone setbacks](https://s3.amazonaws.com/NARAprodstorage/lz/electronic-records/rg-079/NPS_NY/82001192.pdf#page=3) up to the observation deck and the warm lights of the mooring mast. Further right, the **Chrysler Building** has a much cooler glow. Seven silver arches frame triangular windows above the [projecting eagles and patterned brickwork](https://s-media.nyc.gov/agencies/lpc/lp/0992.pdf).

On the right, look for the open bands in the square grid of [432 Park Avenue](https://www.rvapc.com/works/432-park-avenue/). The [bronze and terracotta taper of 111 West 57th Street](https://www.shoparc.com/projects/111-west-57-street-2/), the [curved blue steps of One57](https://www.2portzamparc.com/en/projects/one57-new-york/) and the [glass crown of Central Park Tower](https://www.smithgill.com/work/central_park_tower/) mark **Billionaires’ Row**. The panorama compresses the city and spaces out the slender towers to keep their outlines visible beside your building.

![Both original sprites enlarged three times on a shared grid. The Chrysler spire is one pixel below the Empire State observation deck.](scenery-midtown.png)

Both buildings and the 57th Street group use 0.631 source pixels per metre. The diagram enlarges the sprites three times. Its width labels count the original pixels across each tower at 500 feet. The [Empire State Building’s antenna](https://www.esbnyc.com/about/facts-figures) reaches 1,454 feet. The [Chrysler spire](https://npgallery.nps.gov/GetAsset/1f9124d3-3faa-486f-a083-e1d413aab033) reaches just over 1,046 feet, one source pixel below the Empire State Building’s 1,050-foot observation deck.

The Empire State drawing uses an [approximately 135-foot facade](https://pdhonline.com/courses/a134/a134handout.pdf#page=12) and the [Fifth Avenue bay counts](https://s-media.nyc.gov/agencies/lpc/lp/2000.pdf#page=16). The Chrysler drawing uses the 107½-foot face parallel to Lexington Avenue and the [783-foot occupied level](https://www.skyscrapercenter.com/new-york-city/chrysler-building/422). Some intermediate setbacks and the small ornaments are estimates rounded to whole pixels.

The three drawings and their night lights live in `tools/scenery/empire-state.cjs`, `chrysler.cjs` and `billionaires-row.cjs`. Their positions are in `us-cities.cjs`. Run `node tools/scenery/build.cjs new-york` to rebuild the New York textures. Run `node tools/scenery/midtown-guide.cjs` to check the widths and heights and refresh the scale diagram.

## Tokyo Tower and the Oriental Pearl Tower

![Tokyo Tower at noon and at night, followed by Shanghai’s Oriental Pearl Tower at noon and at night](scenery-towers.png)

**Tokyo** is on the left. The two viewing decks sit at the [150 and 250 metre levels of the 333 metre tower](https://www.tokyotower.co.jp/guidance/). The lattice uses [international orange and white](https://en.tokyotower.co.jp/plan/towerpedia/) with warm lights at night. Look for the lift core behind the curved legs.

**Shanghai** is on the right. The [468 metre Oriental Pearl Tower](https://english.shanghai.gov.cn/en-ScenicSpots/20231205/19a5f5184eca45728fd57a4d4c8efc61.html) has three columns and [stacked observation spheres](https://www.chinbeat.com/en-us/scenic-spot/oriental-pearl-tv-tower/). The red glass has a diamond pattern. The spheres are drawn slightly wider so that you can see the galleries at normal zoom.

The two elevations and their light masks are drawn by `tools/scenery/tokyo-tower.cjs` and `tools/scenery/pearl.cjs`. Run `node tools/scenery/build.cjs tokyo shanghai` to rebuild both.

## Shanghai across the Huangpu

![Four Shanghai landmarks in daylight, at sunset and at night](scenery-shanghai.png)

The three neighboring skyscrapers share one scale and a common ground line. Behind the pink observation spheres, look for the open trapezoid between the [Shanghai World Financial Center observation decks](https://swfc-shanghai.com/pdf/swfc_project_brochure_cn.pdf), the [stepped Jin Mao Tower](https://www.som.com/news/jin-mao-tower-chinas-first-supertall-celebrates-20th-anniversary/) and the twisting edge of [Shanghai Tower](https://www.gensler.com/uploads/document/242/file/Shanghai_Tower_Facade_Design_Process_11_10_2011.pdf). At night, warm gold picks out the tiers and cool blue traces the spiraling glass. The Oriental Pearl is closer to the observer and slightly larger than it would be on the rear skyline.

The editable building silhouettes and lights are in `tools/scenery/swfc.cjs`, `jin-mao.cjs` and `shanghai-tower.cjs`. The draw order in `city.cjs` lets the foreground towers cover windows on more distant buildings. They move together as the camera pans. Rebuild with `node tools/scenery/build.cjs shanghai`.

## Seoul from the Han River

![Seoul with the 63 Building, N Seoul Tower and Lotte World Tower at midday, sunset and night](scenery-seoul.png)

Follow the skyline from left to right. The [63 Building](https://english.visitseoul.net/entertainment/63-Square/ENP000210) has a broad face of [gold reflective glass](https://www.koreatimes.co.kr/business/companies/20111024/14000-windows-on-63-building-up-for-change). The rotating restaurant and circular galleries of [N Seoul Tower](https://www.nseoultower.co.kr/eng/global/intro2.asp) sit on the Namsan ridge. [Lotte World Tower](https://www.kpf.com/project/lotte-world-tower) tapers to a split crown with a [sky bridge](https://www.kpf.com/news/sky-bridge-opens-at-lotte-world-tower-541-meters-above-seoul). There is a sightseeing boat on the [Han River](https://english.seoul.go.kr/service/amusement/parks/). The three landmarks share one compressed view so you can see them beside the playable tower.

Use `tools/scenery/seoul.cjs` for the first two landmarks and `tools/scenery/lotte.cjs` for the third. Their placement and the Namsan apartments live in `city.cjs`. Run `node tools/scenery/build.cjs seoul` after edits.

## Location gallery

[Open all 52 views at full size](scenery-gallery.png). Open **VerticalDistrict-Skylines.html** in the Windows Guide folder to compare the original captures interactively. The arrow keys change location and number keys 1–4 change the light. The columns show 08:12, 12:30, local sunset and 22:00. These are Godot captures with the tower and controls hidden. The same city can look quite different in rain or haze.

![Thirteen labelled rows of pixel-art districts from morning to night](scenery-gallery.png)

These original side-on compositions combine recognizable structures and terrain in the space beside a playable tower. The artist compresses distances and combines viewing angles. The in-game plots are fictional. The links below identify real-world references for the drawings.

| Location | Details to look for |
|---|---|
| Tokyo | From [Odaiba](https://www.gotokyo.org/en/spot/584/index.html), the [two decks of Rainbow Bridge](https://visit-minato-city.tokyo/en/articles/603), [Azabudai Hills](https://www.mori.co.jp/en/projects/azabudaihills/), Tokyo Tower, distant [Skytree observation decks](https://www.tokyo-skytree.jp/floor/), a snowcapped Fuji, a river cruiser and curved street mirrors. |
| Dubai | From [Dubai Creek Harbour](https://www.visitdubai.com/en/articles/best-places-for-dubai-skyline-views), a dhow, the [stepped core and needle of the Burj Khalifa](https://www.som.com/projects/burj-khalifa/), paired triangular crowns, sandy haze and [red-roof taxis](https://www.dubaitaxi.ae/en/our-services/taxi). |
| Hawaii | A Waikīkī view with [Diamond Head](https://dlnr.hawaii.gov/dsp/parks/oahu/diamond-head-state-monument/), [curving hotel balconies](https://www.marriott.com/en-us/hotels/hnlws-sheraton-waikiki/photos/), a [pink hotel](https://www.royal-hawaiian.com/history-overview/), surfboard racks and a [rainbow sail](https://waikikisailing.com/about-us/). |
| Osaka | From [Tombori River Walk](https://osaka-info.jp/experience/en/osaka/spot/476), the oval [Dōtonbori observation wheel](https://www.donki.com/kanransha/), canal boats, bridge traffic, lanterns and illuminated shop fronts. |
| Seoul | Along the Han, the red frames of [Parc.1](https://rshp.com/projects/mixed-use/parc-1/), the 63 Building, N Seoul Tower, Lotte World Tower, riverside apartments and [orange cabs](https://english.visitseoul.net/transportation). |
| Abu Dhabi | From the [marina breakwater](https://commons.wikimedia.org/wiki/File:The_Corniche_as_seen_from_the_Marina_Mall,_Abu_Dhabi,_UAE.JPG), five [Etihad Towers](https://visitabudhabi.ae/en/things-to-do/culture/landmarks-and-architecture/etihad-towers), Emirates Palace, palms, a dhow and [Corniche](https://visitabudhabi.ae/en/where-to-go/beaches/abu-dhabi-corniche) shade canopies. |
| New York | From [Queens](https://www.nyc.gov/assets/planning/download/pdf/applicants/env-review/vanderbilt/07_feis.pdf#page=42), the [Empire State Building](https://www.esbnyc.com/visit/faq), the Chrysler Building, [Billionaires’ Row](#midtown-from-queens), brick blocks and [yellow taxis](https://www.nyc.gov/site/tlc/passengers/your-ride.page). |
| Shanghai | [Lujiazui](https://www.shanghaitourism.org/lujiazui-pudong-skyline/) across the Huangpu, stacked observation spheres, a twisting glass tower, barges and promenade lamps. |
| Hong Kong | [Victoria Harbour](#hong-kong-and-victoria-harbour) from Wan Chai to West Kowloon, Central Plaza, Bank of China Tower, Two IFC, ICC, [green-and-white ferries](https://www.discoverhongkong.com/eng/place-to-go/travel.guide-star-ferry-pier.html) and [red taxis](https://www.td.gov.hk/en/transport_in_hong_kong/public_transport/taxi/details_of_taxi_operating_areas_/). |
| Beijing | [Guomao from the southeast](https://commons.wikimedia.org/wiki/File:Skyline_of_Beijing_CBD_from_the_southeast_(20210907074131).jpg), low western ridges, the [CCTV loop](https://www.oma.com/projects/cctv-headquarters) and the flared top of [China Zun](https://www.kpf.com/project/citic-tower-china-zun). |
| Las Vegas | From the east, the [Strip](https://www.visitlasvegas.com/experience/post/the-strip-the-vegas-way/) with a high observation wheel, illuminated sphere, pyramid, lattice spire and fictional signs against a desert ridge. |
| San Francisco | [Golden Gate Bridge and the bay](#golden-gate-bridge-and-san-francisco-bay), the Marin Headlands, Alcatraz, Angel Island, the Financial District and a [bay catamaran](https://www.goldengate.org/ferry/fleet-status/). |
| Chicago | From [Lake Michigan](https://commons.wikimedia.org/wiki/File:Chicago_skyline_labelled.jpg), Navy Pier, [Willis Tower](https://www.architecture.org/online-resources/buildings-of-chicago/willis-tower), twin antennas, cross bracing, rounded balconies and a [sail on Lake Michigan](https://www.choosechicago.com/listing/tall-ship-windy-2/). |

## How it works

The Godot 4.7.2 .NET project uses GL Compatibility. The tower camera projects a 256-bay world onto a Control. One input-transparent background Control shares the stage behind it. The material draws only the viewport. The HUD, selected room, people, floor markers, warning icons, build previews and diagnostic overlays retain their own colours and input. The existing earth layer covers underground space. The title keeps its independent animation. Civic Center uses Beijing scenery for the tutorial.

**Time and saves.** `Scripts/SceneryClock.cs` evaluates nine smooth lighting keys from the saved simulation tick plus the session's clock origin. The last interval blends into midnight. Independent integer periods for wind, water, traffic and birds wrap before conversion to shader values. A separate hash of profile seed, site and forecast interval chooses the weather. No gameplay random numbers, system clock, shader time or new tower save fields are needed. Reopening the same save restores the current forecast blend and light. Sunrise and sunset are artistic local schedules.

**Layers.** `Scripts/TowerCanvas.DistrictScenery.cs` passes the projected street height, viewport, zoom, depth offsets, clock and effects to `Assets/Scenery/district.gdshader`. Ground, water and street use a common anchor. Far layers have limited vertical travel. Panoramic views extend the generic outer districts while keeping the main landmarks unique. The active city and its light mask share the same integer texture coordinates, including in reflections. Only the active pair and the shared sprite atlas are bound.

## Edit or add a location

1. Edit `Data/backgrounds.json`. Use the exact ID from `Data/locations.json`. The catalog has one profile per playable location. Register a new location with the existing geography system before adding its profile.
2. Set six hex colours and decimal sunrise and sunset hours. In `phases`, predawn through morning are offsets from sunrise, afternoon through night are offsets from sunset, and midnight and midday use clock hours. Keep those nine keys in chronological order. Each controls light, glow, haze, clouds, windows, lamps, signs, reflections and celestial visibility.
3. Set `weather` to a list of Clear, Partly, Overcast, Rain or Haze. Repeat entries for added weight. `weatherHours` is the interval length. `transition` is the fraction at the end used to blend into the next state. Use positive wind and tree values. The cloud, traffic and lighting multipliers are independent.
4. Tune `depthX` and `depthY` in terrain, far, middle, street order. Keep the final two vertical factors at 1 for a fixed waterfront. `water` gives the water band's pixel height, with 0 for land. `framingHeight` reserves space for the skyline and water at street level. The generator checks the highest building. Optional `bridge` values describe the start, end and road height in middle-layer pixels.
5. For new geography, register the skyline in `tools/scenery/city.cjs`. The regional compositions are in `waterfronts.cjs`, `east-cities.cjs`, `us-cities.cjs` and `gulf-island.cjs`. Draw terrain and street in `nature.cjs` and local vehicles in `traffic.cjs`. Set a unique `fleet` slot from 0 to 16, `keepLeft` for the lane direction and `crossing` for the fraction of the water band where the hull travels. Use 0 for no vessel. A water route needs at least 24 water pixels.
6. Rebuild after changing artwork or the visual seed. Use `node tools/scenery/build.cjs` for all locations or append an ID such as `tokyo`. Node uses built-in modules only. Add each new PNG pair to `export_presets.cfg`. Import and test with the commands below.

**Asset format and provenance.** The 27 PNGs are original pixel art drawn with the included Node sources and the rasterizer in `paint.cjs`. No source photographs, downloaded sprites or third-party game artwork are embedded. Each 2560 × 1032 city has a matching `-lights.png`. Terrain occupies rows 0–319, distant architecture 320–639, middle architecture 640–959 and the street 960–1031. Mask RGB is the lit colour. Positive alpha sets the switch-on threshold and values at or above 0.899 designate signs. Near lights follow the street lighting curve. `ambient.png` contains clouds, trees, palms and fleets. A missing city texture falls back to the horizon colour and fails the scenery test. **No missing or provisional artwork remains for the 13 playable locations.**

## Reproduce the checks

Run these commands from the repository root in PowerShell.

```powershell
node tools/scenery/build.cjs
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/check-scenery.ps1 -ImportAssets
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/check-scenery.ps1 -Headless
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/check-scenery.ps1 -Performance
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/export-windows.ps1
```

The desktop check writes captures to `artifacts/scenery-*.png`. Run `node tools/scenery/gallery.cjs` after the full capture to create `artifacts/VerticalDistrict-Skylines.html`. It embeds the 52 views and the Jersey 10 font and license so it works offline. Use `-Pilot` for Tokyo, Dubai and Hawaii. Headless checks do not capture images. The performance run needs a desktop renderer at 1920 × 1080.

### Results on 14 December 2026

All 13 profiles loaded. The renderer produced 52 gallery views. Tests compared both sides of every phase boundary, reloaded sunset and night in each location, restored a rain transition and checked 0×, 1×, 2× and 4×. The camera check covered 1280 × 720, 1672 × 940 and 2560 × 1080, both plot edges, zoom limits, basement, ground, mid-tower and the highest floor. The engine numbers the ground as 0 and the highest floor as 249. Tests also checked paused pixels, camera movement, overlays, room clicks, placement, dock and subway eligibility, one shared material across loads and identical serialized play with effects on and off. Settings tests exercised quality, switches, reduced motion, preview, reset, Apply, Cancel and persistence across a restart.

**Performance.** Windows, Godot 4.7.2 .NET debug build, GL Compatibility, RTX 4060 Laptop GPU, VSync off and no frame cap. Tokyo Central had 85 rooms and 83 people at tick 1220. Each pass replayed the same snapshot at 1× with one simulation step per frame and the HUD active. Two passes in reverse order per mode each used 60 warm-up frames and 240 timed frames.

| Mode | Mean frame | 95th percentile | Frames over 16.67 ms out of 480 | Private MiB | Working set MiB |
|---|---:|---:|---:|---:|---:|
| Background hidden | 3.682 ms | 5.485 ms | 0 | 481.46 | 413.04 |
| Low, motion, weather and parallax off | 3.557 ms | 5.010 ms | 0 | 478.15 | 410.00 |
| High, all effects on | 3.592 ms | 5.230 ms | 0 | 481.32 | 413.55 |

High averaged 0.035 ms more per frame and used 3.18 MiB more private memory than effects off. This small frame-time difference is within normal variation between runs. All six sessions had identical serialized results at tick 1520. Godot reported 70.07 MiB of video memory in each mode with the textures still loaded, so this comparison cannot isolate texture allocation. These are short local measurements on one machine. The camera visited the top floor without filling 250 floors with tenants. Performance at that population remains unmeasured.
