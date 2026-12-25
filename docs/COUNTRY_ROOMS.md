# Country rooms · Previous release

For the current game, use the [Local and Worldwide room guide](WORLDWIDE_ROOMS.md). The tables below document the 234 designs in the earlier country release. Current upkeep, peak shares, collection filters and permissions follow the Worldwide guide.

In Tokyo, open **Build → Local** and choose **From Osaka**. Place Sakai Test Kitchen next to Kanda Cel Studio, then watch the first employees arrive after 08:00. Both offices unlock at Rank 1. Each room keeps the name, artwork and origin of the city that inspired it.

![Canal Takoyaki Bar from Osaka serving customers in Tokyo](local-rooms-cross-city.png)

## Start a district

1. Choose **New Game**, a location and a site. Under **Starting point**, select **Sandbox · furnished tower** to see all 18 of that city's designs. Choose **Lobby only** for a blank layout in Career or Sandbox.
2. Open **Build → Local**. Your city's rooms come first. Use the second menu to filter by category, city, **Original rooms** or **New rooms**. Search by name, origin, country or role. The same designs also appear in their usual categories.
3. Select a room and click its leftmost bay. Right-click to stop placing rooms. Provide a public route to the lobby in both directions, sufficient utilities and any required staff.
4. Inspect the room for its origin, hours, prices and activity. Open **Tower Activity** with **F4** to compare visits, sales and elevator queues.

[See the Local menu in Tokyo](local-rooms-tokyo.png). The furnished tower spans 44 bays and nine levels. The express elevator connects G and the shops on 7. A local elevator and stairs serve both offices on 8. The service elevator gives crews access to every level.

![An Osaka furnished tower at 07:55](furnished-osaka.png)

## Which rooms can I build?

| Country | Locations | Original | New | Available per tower |
|---|---|---:|---:|---:|
| [Japan](#japan) | Tokyo, Osaka | 16 | 20 | 36 |
| [South Korea](#south-korea) | Seoul | 8 | 10 | 18 |
| [United Arab Emirates](#united-arab-emirates) | Dubai, Abu Dhabi | 16 | 20 | 36 |
| [China](#china) | Shanghai, Hong Kong, Beijing | 24 | 30 | 54 |
| [United States](#united-states) | New York, Las Vegas, San Francisco, Chicago, Hawaii | 40 | 50 | 90 |

Career starts at Rank 1. Sandbox opens every rank. Both modes use the tower's country. Docks still require a Hawaii waterfront plot. Subway construction still requires an eligible site, a connection and enough underground space.

The 234 local designs join 286 existing facilities for 520 catalogue entries in this edition. The original 104 designs and 130 additions each have their own PNG. [Browse all 18 Tokyo interiors](local-tokyo.png).

### Reading the tables

- **Rank** marks the first career unlock. Every design occupies one floor. **Bays** gives its width and **Capacity** counts people.
- **Build** is a one-time cost. **Price** is the initial rate. New prices apply to future agreements. Signed leases, bookings and accepted orders keep their terms. Bulk changes under **Manage → Pricing** match the exact design.
- **Hours** can extend past midnight. **Peak** marks the busiest window for scheduled arrivals. Access, capacity, service and customer budgets affect completed visits. Workers can make additional lunch trips.
- **Leisure** visitors pay once on arrival. Services and decor draw visitors without charging admission. They still use utilities and incur upkeep.
- **Office** leases run for 7 or 14 days. Residential agreements run for 30 days. Local hotel check-in begins at 15:00. The hotel charges for each occupied night at midnight. Checkout is at 11:00. Give housekeeping a route and allow 30 to 60 minutes for cleaning once the crew arrives.

### Existing saves

Open **Load Game** or drop a single compatible `.vdsave` onto the title screen, an open tower or the Load browser. Confirming the import creates a separate copy. Review the preview and choose **Load** to switch towers. The saved location determines the Local menu. If daily traffic is disabled in an older tower, enable it under **F4 → Rooms** to see scheduled arrivals.

### Edition and balance

This edition runs on Godot 4.7.2 .NET. The 104 designs marked as original in the guide had no matching IDs or sprites in this project's starting catalogue. All 234 designs have stable IDs and new artwork here. The game supports compatible saves from this project's earlier releases. Saves from a separate GDScript edition have not been verified.

The tables give the base figures for each room. In this edition, scheduled visits have three times the weight per minute during the peak window, with the same daily total. Daily upkeep starts at 0.5% of the build price. Each assigned employee in a staffed local business costs $45 per day before overtime.

## Japan

### Tokyo

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Kanda Cel Studio** · New | Office | 1 | 6 | 8 | $2,885 | $146 / day | 08:00–18:00 | — | 7 days |
| **Shinagawa Robotics** · New | Office | 2 | 8 | 16 | $4,800 | $325 / day | 08:00–18:00 | — | 14 days |
| **Paper Lantern Stationery** | Shop | 2 | 5 | 10 | $3,530 | $7.60 / sale | 07:00–21:00 | 07:30–09:30 | 32 visits |
| **Asakusa Indigo House** · New | Shop | 3 | 5 | 10 | $5,075 | $22.40 / sale | 10:00–20:30 | 13:30–16:00 | 23 visits |
| **Ginza Matcha Counter** | Café | 1 | 5 | 14 | $3,520 | $6.50 / sale | 06:30–21:00 | 07:30–09:30 | 38 visits |
| **Berry Sando Café** · New | Café | 1 | 4 | 9 | $3,155 | $7.40 / sale | 07:00–19:00 | 11:30–14:00 | 35 visits |
| **Midnight Ramen** | Restaurant | 2 | 5 | 12 | $5,270 | $11.30 / sale | 11:00–02:00 | 21:00–00:00 | 34 visits |
| **Ginza Sushi Loop** · New | Restaurant | 4 | 6 | 20 | $9,470 | $21.50 / sale | 11:00–23:00 | 17:30–20:00 | 47 visits |
| **Crane Game Hall** | Leisure | 3 | 6 | 18 | $6,735 | $8.70 / ticket | 10:00–23:00 | 16:30–19:30 | 38 visits |
| **Shibuya Light Room** · New | Leisure | 4 | 6 | 24 | $9,160 | $18.50 / ticket | 12:00–23:30 | 18:00–21:00 | 40 visits |
| **Station Parcel Hub** | Service | 1 | 4 | 8 | $1,210 | Free | 06:00–23:00 | 17:30–20:00 | 26 visits |
| **Kanda Eye Clinic** · New | Service | 3 | 4 | 7 | $1,470 | Free | 08:30–18:30 | 09:30–11:30 | 18 visits |
| **Tatami Guest Room** | Hotel | 3 | 5 | 2 | $4,045 | $228 / night | 24 h | — | 2 nights |
| **Moonrise Double** · New | Hotel | 5 | 5 | 2 | $5,615 | $312 / night | 24 h | — | 3 nights |
| **Sumida Loft** | Residential | 1 | 4 | 2 | $3,615 | $105 / day | 24 h | — | 30 days |
| **Koenji Timber Studio** · New | Residential | 1 | 4 | 1 | $3,905 | $88 / day | 24 h | — | 30 days |
| **Sakura Courtyard** | Decor room | 1 | 5 | 10 | $620 | Free | 07:00–21:00 | 11:30–14:00 | 15 visits |
| **Maple Gravel Court** · New | Decor room | 1 | 5 | 9 | $620 | Free | 06:00–21:00 | 12:00–14:00 | 18 visits |

### Osaka

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Sakai Test Kitchen** · New | Office | 1 | 6 | 7 | $2,835 | $131 / day | 08:00–18:00 | — | 7 days |
| **Naniwa Freight Desk** · New | Office | 2 | 8 | 13 | $4,530 | $244 / day | 08:00–18:00 | — | 14 days |
| **Sakai Cutlery Shop** | Shop | 3 | 5 | 9 | $5,545 | $32.10 / sale | 09:00–20:30 | 14:30–17:30 | 19 visits |
| **Dotonbori Candy Shop** · New | Shop | 2 | 5 | 12 | $4,140 | $8.90 / sale | 09:00–22:00 | 15:00–17:30 | 41 visits |
| **Vinyl Kissaten** | Café | 1 | 5 | 12 | $3,170 | $5.90 / sale | 07:30–20:00 | 09:00–11:00 | 30 visits |
| **Melon Float Parlour** · New | Café | 2 | 4 | 10 | $3,150 | $6.80 / sale | 10:00–21:30 | 14:30–16:30 | 33 visits |
| **Canal Takoyaki Bar** | Restaurant | 2 | 5 | 15 | $5,390 | $8.50 / sale | 10:30–23:00 | 11:30–14:00 | 48 visits |
| **Umeda Griddle** · New | Restaurant | 2 | 6 | 18 | $7,150 | $14.70 / sale | 10:30–23:00 | 11:30–13:30 | 44 visits |
| **Namba Comedy Stage** | Leisure | 2 | 6 | 24 | $7,730 | $15.90 / ticket | 15:00–23:30 | 18:30–21:00 | 38 visits |
| **Namba Tenpin Club** · New | Leisure | 3 | 6 | 18 | $7,425 | $13.40 / ticket | 11:00–00:30 | 18:30–21:00 | 35 visits |
| **Luggage Lounge** | Service | 3 | 5 | 10 | $1,740 | Free | 07:00–22:00 | 09:30–12:30 | 24 visits |
| **Festival Guide Desk** · New | Service | 1 | 4 | 8 | $1,210 | Free | 08:00–20:00 | 09:30–11:30 | 24 visits |
| **Ferris Wheel Double** | Hotel | 3 | 5 | 2 | $4,045 | $198 / night | 24 h | — | 2 nights |
| **Canal Light Twin** · New | Hotel | 3 | 5 | 2 | $4,765 | $216 / night | 24 h | — | 2 nights |
| **Canal Side Flat** | Residential | 1 | 5 | 3 | $4,465 | $114 / day | 24 h | — | 30 days |
| **Sakai Merchant Flat** · New | Residential | 2 | 5 | 3 | $5,110 | $129 / day | 24 h | — | 30 days |
| **Lantern Walk** | Decor room | 1 | 5 | 9 | $620 | Free | 09:00–23:30 | 18:30–21:00 | 20 visits |
| **Wisteria Bench** · New | Decor room | 1 | 5 | 10 | $620 | Free | 07:30–21:00 | 14:30–16:30 | 17 visits |

## South Korea

### Seoul

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Mapo Sound Studio** · New | Office | 1 | 6 | 7 | $2,905 | $152 / day | 08:00–18:00 | — | 7 days |
| **Pangyo Games Office** · New | Office | 2 | 8 | 16 | $4,810 | $327 / day | 08:00–18:00 | — | 14 days |
| **Hongdae Record Shop** | Shop | 3 | 5 | 11 | $5,105 | $18.60 / sale | 10:00–23:00 | 17:30–20:30 | 28 visits |
| **Myeongdong Skincare** · New | Shop | 3 | 5 | 11 | $6,065 | $19.80 / sale | 09:30–22:30 | 16:00–19:00 | 36 visits |
| **Cloud Cake Café** | Café | 3 | 5 | 15 | $4,010 | $8.20 / sale | 09:00–22:00 | 14:30–17:00 | 34 visits |
| **Seongsu Salt Bread** · New | Café | 2 | 4 | 12 | $3,310 | $6.40 / sale | 07:00–20:00 | 07:30–10:00 | 40 visits |
| **Mapo Table Grill** | Restaurant | 4 | 6 | 20 | $8,480 | $21.40 / sale | 11:30–00:00 | 18:00–21:00 | 38 visits |
| **Jongno Stew House** · New | Restaurant | 2 | 5 | 16 | $6,250 | $13.50 / sale | 10:00–23:00 | 11:30–14:00 | 43 visits |
| **Neon Noraebang** | Leisure | 1 | 6 | 14 | $6,455 | $12.90 / ticket | 14:00–03:00 | 21:00–00:30 | 33 visits |
| **Digital Arena** · New | Leisure | 3 | 6 | 20 | $7,935 | $12.40 / ticket | 11:00–03:00 | 20:00–23:30 | 46 visits |
| **Portrait Booth Studio** | Service | 1 | 4 | 6 | $1,210 | Free | 10:00–22:00 | 16:30–19:00 | 17 visits |
| **Han River Laundry** · New | Service | 2 | 4 | 7 | $1,340 | Free | 06:00–00:00 | 18:30–21:00 | 20 visits |
| **Hanok Garden Room** | Hotel | 3 | 5 | 2 | $4,045 | $224 / night | 24 h | — | 3 nights |
| **Namsan Violet Suite** · New | Hotel | 4 | 5 | 2 | $5,220 | $275 / night | 24 h | — | 2 nights |
| **Han River Studio** | Residential | 1 | 4 | 2 | $3,615 | $103 / day | 24 h | — | 30 days |
| **Yeonnam Wardrobe Flat** · New | Residential | 1 | 5 | 2 | $4,935 | $143 / day | 24 h | — | 30 days |
| **Pine Reflection Court** | Decor room | 2 | 6 | 8 | $820 | Free | 06:00–22:00 | 17:00–19:30 | 14 visits |
| **Bamboo Basin** · New | Decor room | 2 | 5 | 8 | $715 | Free | 07:00–22:00 | 17:00–19:30 | 14 visits |

## United Arab Emirates

### Dubai

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Creek Yacht Studio** · New | Office | 1 | 6 | 8 | $3,035 | $189 / day | 08:00–18:00 | — | 7 days |
| **Dune Architecture** · New | Office | 2 | 8 | 15 | $4,990 | $383 / day | 08:00–18:00 | — | 14 days |
| **Oud Perfume Atelier** | Shop | 3 | 5 | 9 | $6,725 | $42.20 / sale | 10:00–23:00 | 18:00–21:00 | 20 visits |
| **Marina Goldsmith** · New | Shop | 5 | 5 | 9 | $8,945 | $67.50 / sale | 10:00–23:00 | 18:00–20:30 | 18 visits |
| **Saffron Coffee Bar** | Café | 2 | 5 | 12 | $3,985 | $9.60 / sale | 07:30–23:00 | 15:00–18:00 | 32 visits |
| **Pistachio Court** · New | Café | 3 | 4 | 12 | $4,225 | $11.60 / sale | 08:00–23:00 | 14:30–17:00 | 35 visits |
| **Ember Flatbread House** | Restaurant | 3 | 6 | 18 | $7,480 | $18.40 / sale | 11:00–00:30 | 19:00–22:00 | 36 visits |
| **Creek Spice Kitchen** · New | Restaurant | 3 | 6 | 19 | $8,920 | $26.40 / sale | 11:30–00:30 | 19:00–22:00 | 36 visits |
| **Desert Sky Planetarium** | Leisure | 4 | 6 | 26 | $10,620 | $24.60 / ticket | 10:00–23:30 | 18:30–21:00 | 42 visits |
| **Dune Racing Lounge** · New | Leisure | 3 | 6 | 16 | $10,165 | $27.50 / ticket | 12:00–01:00 | 19:00–22:00 | 37 visits |
| **Hotel Baggage Desk** | Service | 3 | 5 | 8 | $1,740 | Free | 06:00–23:00 | 14:00–16:30 | 28 visits |
| **Marina Concierge** · New | Service | 1 | 4 | 8 | $1,210 | Free | 06:00–00:00 | 14:30–17:00 | 28 visits |
| **Golden Dune Suite** | Hotel | 4 | 6 | 3 | $4,960 | $389 / night | 24 h | — | 3 nights |
| **Stargazer Suite** · New | Hotel | 5 | 6 | 2 | $6,785 | $468 / night | 24 h | — | 4 nights |
| **Marina Residence** | Residential | 4 | 5 | 3 | $5,110 | $245 / day | 24 h | — | 30 days |
| **Palm Glass Penthouse** · New | Residential | 5 | 5 | 3 | $6,305 | $295 / day | 24 h | — | 30 days |
| **Desert Rock Garden** | Decor room | 1 | 6 | 10 | $725 | Free | 08:00–22:00 | 17:00–19:30 | 18 visits |
| **Cactus Steps** · New | Decor room | 1 | 5 | 9 | $620 | Free | 06:00–21:30 | 16:30–19:00 | 16 visits |

### Abu Dhabi

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Saadiyat Curators** · New | Office | 1 | 6 | 7 | $2,955 | $166 / day | 08:00–18:00 | — | 7 days |
| **Masdar Energy Office** · New | Office | 2 | 8 | 14 | $4,750 | $309 / day | 08:00–18:00 | — | 14 days |
| **Weaver’s Market** | Shop | 3 | 5 | 8 | $5,635 | $34.80 / sale | 09:30–21:30 | 15:30–18:00 | 18 visits |
| **Pearl Divers’ Vault** · New | Shop | 5 | 5 | 8 | $7,935 | $59.60 / sale | 09:30–22:00 | 15:00–17:30 | 17 visits |
| **Date Palm Café** | Café | 1 | 5 | 16 | $3,460 | $7.80 / sale | 07:00–22:00 | 08:30–11:00 | 30 visits |
| **Cardamom Courtyard** · New | Café | 1 | 4 | 11 | $3,225 | $8.80 / sale | 06:30–21:00 | 07:30–10:00 | 31 visits |
| **Pearl Coast Grill** | Restaurant | 5 | 6 | 20 | $8,970 | $23.90 / sale | 11:30–23:00 | 18:30–21:00 | 36 visits |
| **Coral Arch Kitchen** · New | Restaurant | 3 | 6 | 18 | $8,400 | $23.50 / sale | 11:00–23:00 | 18:00–20:30 | 36 visits |
| **Sculpture Salon** | Leisure | 4 | 6 | 18 | $8,100 | $16.50 / ticket | 10:00–21:30 | 15:00–18:00 | 32 visits |
| **Falcon Star Terrace** · New | Leisure | 4 | 6 | 20 | $8,760 | $21.30 / ticket | 16:00–00:30 | 20:00–22:30 | 31 visits |
| **Translation Desk** | Service | 1 | 5 | 7 | $1,480 | Free | 08:00–19:00 | 08:30–11:00 | 20 visits |
| **Manuscript Workshop** · New | Service | 4 | 4 | 6 | $1,600 | Free | 09:00–18:00 | 13:00–15:00 | 15 visits |
| **Pearl Arch Suite** | Hotel | 4 | 5 | 2 | $4,310 | $318 / night | 24 h | — | 3 nights |
| **Oasis Garden King** · New | Hotel | 4 | 5 | 2 | $5,280 | $292 / night | 24 h | — | 3 nights |
| **Corniche Family Flat** | Residential | 2 | 5 | 4 | $4,680 | $175 / day | 24 h | — | 30 days |
| **Limestone Arch Home** · New | Residential | 2 | 5 | 4 | $5,320 | $192 / day | 24 h | — | 30 days |
| **Date Palm Court** | Decor room | 1 | 6 | 12 | $725 | Free | 06:30–21:30 | 16:30–19:00 | 20 visits |
| **Mosaic Fountain** · New | Decor room | 3 | 5 | 10 | $810 | Free | 07:30–22:00 | 17:00–19:30 | 19 visits |

## China

### Shanghai

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Bund Fashion Studio** · New | Office | 1 | 6 | 8 | $2,925 | $158 / day | 08:00–18:00 | — | 7 days |
| **Pudong Cargo Control** · New | Office | 2 | 8 | 15 | $4,780 | $319 / day | 08:00–18:00 | — | 14 days |
| **Bund Silk Studio** | Shop | 3 | 5 | 10 | $5,775 | $29.80 / sale | 10:00–21:30 | 14:30–17:00 | 22 visits |
| **Jade Porcelain Shop** · New | Shop | 3 | 5 | 9 | $5,585 | $25.70 / sale | 09:30–21:00 | 14:30–17:00 | 24 visits |
| **Osmanthus Cake Café** | Café | 3 | 5 | 14 | $3,800 | $7.40 / sale | 09:00–21:30 | 14:00–16:30 | 32 visits |
| **Jasmine Leaf Café** · New | Café | 1 | 4 | 10 | $3,185 | $7.80 / sale | 08:00–20:30 | 13:30–16:00 | 34 visits |
| **Soup Dumpling House** | Restaurant | 2 | 5 | 17 | $6,310 | $12.90 / sale | 09:30–22:30 | 11:30–13:30 | 46 visits |
| **Lane Claypot Kitchen** · New | Restaurant | 3 | 5 | 16 | $7,090 | $15.90 / sale | 10:30–22:00 | 11:30–14:00 | 44 visits |
| **Future Forms Expo** | Leisure | 4 | 6 | 24 | $9,990 | $19.70 / ticket | 09:00–20:00 | 10:00–12:00 | 46 visits |
| **Bund Ballroom** · New | Leisure | 4 | 6 | 24 | $10,270 | $23.50 / ticket | 16:00–00:30 | 19:00–22:00 | 41 visits |
| **Expo Print Workshop** | Service | 1 | 5 | 7 | $1,480 | Free | 07:00–19:30 | 07:30–10:00 | 23 visits |
| **Expo Parcel Station** · New | Service | 1 | 4 | 8 | $1,210 | Free | 06:00–23:00 | 16:30–19:00 | 27 visits |
| **Deco Business Suite** | Hotel | 5 | 6 | 2 | $5,225 | $356 / night | 24 h | — | 3 nights |
| **Huangpu Skyline King** · New | Hotel | 5 | 5 | 2 | $5,635 | $318 / night | 24 h | — | 2 nights |
| **Pudong River Flat** | Residential | 2 | 5 | 3 | $4,680 | $166 / day | 24 h | — | 30 days |
| **Piano Lane Apartment** · New | Residential | 4 | 5 | 3 | $5,760 | $196 / day | 24 h | — | 30 days |
| **Moon Gate Garden** | Decor room | 2 | 6 | 10 | $820 | Free | 08:00–21:00 | 15:00–17:30 | 19 visits |
| **Plum Window** · New | Decor room | 1 | 5 | 9 | $620 | Free | 06:30–21:00 | 12:00–14:00 | 17 visits |

### Hong Kong

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Kowloon Film Office** · New | Office | 1 | 6 | 8 | $3,015 | $183 / day | 08:00–18:00 | — | 7 days |
| **Harbour Underwriters** · New | Office | 2 | 8 | 14 | $4,900 | $354 / day | 08:00–18:00 | — | 14 days |
| **Tea Tin Merchant** | Shop | 2 | 4 | 8 | $4,160 | $15.40 / sale | 08:30–21:00 | 10:30–13:00 | 29 visits |
| **Mong Kok Miniatures** · New | Shop | 3 | 4 | 10 | $4,925 | $17.60 / sale | 10:00–22:00 | 15:30–18:00 | 32 visits |
| **Milk Tea Corner** | Café | 1 | 4 | 12 | $3,145 | $6.10 / sale | 06:30–21:30 | 07:30–09:30 | 42 visits |
| **Egg Tart Window** · New | Café | 2 | 4 | 11 | $3,440 | $5.90 / sale | 06:30–20:00 | 07:30–09:30 | 48 visits |
| **Dim Sum Parlour** | Restaurant | 3 | 5 | 18 | $7,140 | $15.40 / sale | 07:30–21:00 | 10:30–13:00 | 46 visits |
| **Roast House Noodles** · New | Restaurant | 2 | 5 | 16 | $6,380 | $12.40 / sale | 10:30–23:30 | 11:30–13:30 | 49 visits |
| **Harbour Cinema** | Leisure | 3 | 6 | 22 | $8,185 | $14.80 / ticket | 12:00–01:30 | 18:30–21:00 | 42 visits |
| **Jade Snooker Hall** · New | Leisure | 2 | 6 | 16 | $6,880 | $12.80 / ticket | 12:00–02:00 | 19:30–22:30 | 34 visits |
| **Same Day Tailor** | Service | 1 | 4 | 6 | $1,210 | Free | 09:00–20:30 | 16:30–19:00 | 21 visits |
| **Kowloon Photo Lab** · New | Service | 1 | 4 | 6 | $1,210 | Free | 09:30–20:30 | 16:30–18:30 | 18 visits |
| **Harbour Double** | Hotel | 3 | 4 | 2 | $3,395 | $192 / night | 24 h | — | 2 nights |
| **Harbour Sleep Pods** · New | Hotel | 3 | 4 | 4 | $3,975 | $176 / night | 24 h | — | 2 nights |
| **Kowloon Loft** | Residential | 1 | 4 | 2 | $3,615 | $116 / day | 24 h | — | 30 days |
| **Foldaway Flat** · New | Residential | 1 | 4 | 2 | $4,025 | $123 / day | 24 h | — | 30 days |
| **Lantern Terrace** | Decor room | 1 | 5 | 8 | $620 | Free | 09:00–23:00 | 18:00–20:30 | 19 visits |
| **Oriole Glass Garden** · New | Decor room | 1 | 5 | 9 | $620 | Free | 07:30–20:00 | 10:30–13:00 | 20 visits |

### Beijing

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Hutong Ink Studio** · New | Office | 1 | 6 | 7 | $2,855 | $137 / day | 08:00–18:00 | — | 7 days |
| **Capital Rail Design** · New | Office | 2 | 8 | 15 | $4,700 | $296 / day | 08:00–18:00 | — | 14 days |
| **Painted Kite Shop** | Shop | 3 | 5 | 9 | $4,515 | $16.80 / sale | 09:00–20:00 | 13:30–16:00 | 24 visits |
| **Enamel Lantern Shop** · New | Shop | 3 | 5 | 9 | $5,355 | $24.80 / sale | 09:00–20:30 | 13:30–16:00 | 23 visits |
| **Courtyard Teahouse** | Café | 1 | 5 | 13 | $3,380 | $7.30 / sale | 07:30–21:30 | 09:30–11:30 | 30 visits |
| **Hawthorn Sugar Bar** · New | Café | 3 | 4 | 10 | $3,275 | $5.70 / sale | 09:00–21:30 | 14:30–17:00 | 38 visits |
| **Lacquer Duck House** | Restaurant | 3 | 6 | 20 | $8,330 | $22.50 / sale | 11:00–22:30 | 17:30–20:00 | 37 visits |
| **Copper Pot Kitchen** · New | Restaurant | 4 | 6 | 18 | $8,660 | $20.70 / sale | 11:00–23:00 | 18:00–20:30 | 41 visits |
| **Shadow Play Theatre** | Leisure | 4 | 6 | 22 | $8,720 | $17.20 / ticket | 11:00–22:00 | 16:30–19:00 | 38 visits |
| **Vermilion Opera Hall** · New | Leisure | 4 | 6 | 24 | $9,860 | $23.80 / ticket | 13:00–22:00 | 17:30–19:30 | 37 visits |
| **Interpreter Centre** | Service | 3 | 5 | 8 | $1,740 | Free | 07:00–19:30 | 08:00–10:00 | 24 visits |
| **Hutong Cycle Station** · New | Service | 1 | 4 | 7 | $1,210 | Free | 06:30–19:30 | 07:00–09:30 | 22 visits |
| **Red Gate Guest Room** | Hotel | 3 | 5 | 2 | $4,045 | $213 / night | 24 h | — | 3 nights |
| **Winter Court Twin** · New | Hotel | 3 | 5 | 2 | $4,795 | $227 / night | 24 h | — | 2 nights |
| **Courtyard Family Flat** | Residential | 2 | 5 | 4 | $4,680 | $161 / day | 24 h | — | 30 days |
| **Blue Tile Home** · New | Residential | 2 | 5 | 4 | $5,220 | $162 / day | 24 h | — | 30 days |
| **Peony Court** | Decor room | 1 | 5 | 9 | $620 | Free | 07:30–20:30 | 12:00–14:00 | 17 visits |
| **Guardian Lion Court** · New | Decor room | 2 | 5 | 10 | $715 | Free | 07:00–20:30 | 12:00–14:30 | 18 visits |

## United States

### New York

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **SoHo Press Office** · New | Office | 1 | 6 | 8 | $3,045 | $194 / day | 08:00–18:00 | — | 7 days |
| **Midtown Trading Floor** · New | Office | 2 | 8 | 16 | $5,030 | $395 / day | 08:00–18:00 | — | 14 days |
| **Corner Newsstand** | Shop | 2 | 4 | 8 | $3,130 | $5.60 / sale | 05:30–21:00 | 07:00–09:30 | 43 visits |
| **Village Vinyl** · New | Shop | 3 | 5 | 11 | $5,525 | $21.60 / sale | 10:00–23:00 | 17:30–20:00 | 28 visits |
| **Bagel & Brew** | Café | 1 | 5 | 14 | $4,110 | $8.10 / sale | 06:00–18:00 | 07:00–10:00 | 45 visits |
| **Crosstown Cheesecake** · New | Café | 3 | 4 | 12 | $3,755 | $8.70 / sale | 07:30–23:00 | 14:00–16:30 | 36 visits |
| **Brick Oven Slices** | Restaurant | 3 | 5 | 16 | $6,410 | $11.50 / sale | 10:30–01:00 | 11:30–14:00 | 49 visits |
| **Lexington Deli** · New | Restaurant | 2 | 5 | 16 | $7,060 | $14.30 / sale | 06:00–21:00 | 11:30–13:30 | 52 visits |
| **Skyline Lookout** | Leisure | 4 | 6 | 24 | $10,370 | $23.40 / ticket | 09:00–23:30 | 17:00–20:00 | 42 visits |
| **Emerald Piano Room** · New | Leisure | 4 | 6 | 21 | $10,700 | $27.60 / ticket | 16:30–01:30 | 19:30–22:00 | 38 visits |
| **Bike Courier Depot** | Service | 2 | 4 | 8 | $1,340 | Free | 07:00–20:00 | 08:30–11:00 | 29 visits |
| **Night Owl Laundry** · New | Service | 2 | 4 | 9 | $1,340 | Free | 24 h | 20:30–23:00 | 26 visits |
| **Midtown Loft Hotel** | Hotel | 3 | 5 | 2 | $4,045 | $287 / night | 24 h | — | 2 nights |
| **Broadway Deco Suite** · New | Hotel | 5 | 6 | 2 | $6,545 | $398 / night | 24 h | — | 3 nights |
| **Brownstone Apartment** | Residential | 3 | 5 | 3 | $4,895 | $202 / day | 24 h | — | 30 days |
| **Chelsea Easel Loft** · New | Residential | 3 | 5 | 2 | $5,635 | $224 / day | 24 h | — | 30 days |
| **Ironwork Garden** | Decor room | 1 | 6 | 10 | $725 | Free | 06:00–21:00 | 12:00–14:30 | 18 visits |
| **Brick Lane Park** · New | Decor room | 1 | 5 | 9 | $620 | Free | 06:00–22:00 | 12:00–14:00 | 21 visits |

### Las Vegas

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Marquee Booking Desk** · New | Office | 1 | 6 | 8 | $2,935 | $159 / day | 08:00–18:00 | — | 7 days |
| **Strip Lighting Office** · New | Office | 3 | 8 | 14 | $5,070 | $335 / day | 08:00–18:00 | — | 14 days |
| **Neon Boot Boutique** | Shop | 3 | 5 | 8 | $6,395 | $35.40 / sale | 10:00–00:00 | 18:00–21:00 | 22 visits |
| **Showcase Costumes** · New | Shop | 6 | 5 | 10 | $8,740 | $47.40 / sale | 10:00–23:00 | 15:30–18:00 | 24 visits |
| **Pink Chrome Café** | Café | 1 | 5 | 16 | $4,130 | $8.80 / sale | 07:00–03:00 | 22:30–01:00 | 42 visits |
| **Neon Donut Bar** · New | Café | 1 | 4 | 12 | $3,435 | $7.50 / sale | 24 h | 22:30–01:30 | 42 visits |
| **Velvet Steakhouse** | Restaurant | 5 | 6 | 20 | $10,070 | $31.80 / sale | 16:00–02:00 | 19:00–22:00 | 34 visits |
| **Golden Buffet** · New | Restaurant | 6 | 6 | 24 | $14,200 | $36.40 / sale | 08:00–00:00 | 17:30–20:30 | 51 visits |
| **Starlight Revue** | Leisure | 4 | 6 | 26 | $13,000 | $32.80 / ticket | 17:00–03:00 | 20:30–00:30 | 46 visits |
| **Midnight Mini Golf** · New | Leisure | 3 | 6 | 18 | $8,925 | $17.90 / ticket | 12:00–03:00 | 20:30–00:30 | 43 visits |
| **Show Ticket Desk** | Service | 1 | 5 | 9 | $1,480 | Free | 10:00–23:00 | 16:30–19:00 | 27 visits |
| **Bouquet Wedding Desk** · New | Service | 1 | 4 | 8 | $1,210 | Free | 10:00–23:00 | 15:00–17:30 | 21 visits |
| **Velvet Sky Suite** | Hotel | 4 | 6 | 3 | $4,960 | $378 / night | 24 h | — | 3 nights |
| **Flamingo Road Twin** · New | Hotel | 3 | 5 | 2 | $4,755 | $214 / night | 24 h | — | 2 nights |
| **Neon Penthouse** | Residential | 4 | 5 | 3 | $5,110 | $259 / day | 24 h | — | 30 days |
| **Velvet Billiard Loft** · New | Residential | 4 | 5 | 3 | $5,910 | $241 / day | 24 h | — | 30 days |
| **Light Sculpture Walk** | Decor room | 2 | 6 | 10 | $820 | Free | 12:00–02:00 | 21:00–00:00 | 25 visits |
| **Neon Mirror Hall** · New | Decor room | 2 | 5 | 12 | $715 | Free | 11:00–03:00 | 21:30–00:30 | 26 visits |

### San Francisco

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Mission App Studio** · New | Office | 1 | 6 | 8 | $3,065 | $199 / day | 08:00–18:00 | — | 7 days |
| **Pacific Survey Office** · New | Office | 2 | 8 | 15 | $4,960 | $372 / day | 08:00–18:00 | — | 14 days |
| **Hilltop Cycles** | Shop | 3 | 5 | 9 | $5,405 | $26.40 / sale | 08:00–19:30 | 10:30–13:00 | 22 visits |
| **Castro Flower Market** · New | Shop | 2 | 5 | 10 | $4,920 | $18.60 / sale | 07:30–19:30 | 15:30–18:00 | 28 visits |
| **Sourdough & Steam** | Café | 1 | 5 | 15 | $3,860 | $8.30 / sale | 06:00–18:30 | 07:30–10:00 | 38 visits |
| **Fogline Pour Over** · New | Café | 3 | 4 | 10 | $3,635 | $7.80 / sale | 06:00–18:00 | 07:30–10:00 | 37 visits |
| **Wharf Chowder Bar** | Restaurant | 2 | 5 | 16 | $6,100 | $14.90 / sale | 10:30–22:00 | 11:30–14:00 | 37 visits |
| **Mission Taco Kitchen** · New | Restaurant | 2 | 5 | 16 | $6,560 | $13.40 / sale | 10:30–23:00 | 11:30–13:30 | 48 visits |
| **Orbit Science Lab** | Leisure | 4 | 6 | 20 | $8,630 | $18.70 / ticket | 09:00–20:30 | 13:00–15:30 | 34 visits |
| **Wharf Model Museum** · New | Leisure | 4 | 6 | 21 | $8,320 | $15.90 / ticket | 09:30–20:00 | 13:00–15:30 | 36 visits |
| **Bike Repair Bench** | Service | 1 | 4 | 6 | $1,210 | Free | 07:00–19:30 | 15:30–18:00 | 21 visits |
| **Hilltop Pet Clinic** · New | Service | 2 | 4 | 7 | $1,340 | Free | 08:00–19:00 | 15:30–18:00 | 20 visits |
| **Bay Window Inn** | Hotel | 3 | 5 | 2 | $4,045 | $244 / night | 24 h | — | 3 nights |
| **Sunset Bridge King** · New | Hotel | 5 | 5 | 2 | $5,675 | $332 / night | 24 h | — | 3 nights |
| **Painted Bay Flat** | Residential | 1 | 5 | 3 | $4,465 | $179 / day | 24 h | — | 30 days |
| **Bay Music Studio** · New | Residential | 4 | 5 | 2 | $5,820 | $214 / day | 24 h | — | 30 days |
| **Redwood Retreat** | Decor room | 2 | 6 | 10 | $820 | Free | 07:00–21:00 | 12:00–14:30 | 18 visits |
| **Succulent Steps** · New | Decor room | 1 | 5 | 9 | $620 | Free | 07:00–21:00 | 11:30–14:00 | 17 visits |

### Chicago

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Loop Drafting Studio** · New | Office | 1 | 6 | 8 | $2,965 | $169 / day | 08:00–18:00 | — | 7 days |
| **Lakefront Exchange** · New | Office | 2 | 8 | 16 | $4,880 | $348 / day | 08:00–18:00 | — | 14 days |
| **Lakeside Jazz Records** | Shop | 3 | 5 | 10 | $4,745 | $17.30 / sale | 10:00–21:30 | 16:30–19:00 | 26 visits |
| **North Side Baseball** · New | Shop | 3 | 5 | 10 | $6,205 | $29.60 / sale | 09:30–21:00 | 14:30–17:30 | 25 visits |
| **Lakefront Roasters** | Café | 1 | 5 | 15 | $3,630 | $7.10 / sale | 06:30–20:00 | 07:30–10:00 | 38 visits |
| **Birch Cocoa Café** · New | Café | 1 | 4 | 12 | $2,945 | $6.80 / sale | 07:00–21:30 | 15:30–17:30 | 32 visits |
| **Deep Dish Kitchen** | Restaurant | 3 | 6 | 20 | $7,950 | $17.60 / sale | 11:00–23:00 | 17:30–20:00 | 43 visits |
| **Loop Dog Stand** · New | Restaurant | 2 | 5 | 14 | $5,840 | $9.80 / sale | 10:00–22:30 | 11:30–13:30 | 51 visits |
| **Brass Rail Jazz Club** | Leisure | 4 | 6 | 22 | $9,960 | $23.10 / ticket | 16:00–01:30 | 19:00–22:00 | 39 visits |
| **Lakeside Roller Rink** · New | Leisure | 2 | 6 | 22 | $8,010 | $16.50 / ticket | 12:00–00:00 | 18:00–21:00 | 40 visits |
| **Convention Check-In** | Service | 1 | 5 | 8 | $1,480 | Free | 07:00–19:00 | 07:30–09:30 | 30 visits |
| **Loop Shoe Repair** · New | Service | 1 | 4 | 6 | $1,210 | Free | 07:00–18:30 | 07:30–09:30 | 17 visits |
| **Lakeview King Room** | Hotel | 3 | 5 | 2 | $4,045 | $254 / night | 24 h | — | 2 nights |
| **Stockyard Brick Suite** · New | Hotel | 4 | 5 | 2 | $5,240 | $279 / night | 24 h | — | 2 nights |
| **Prairie Loft** | Residential | 2 | 5 | 3 | $4,680 | $156 / day | 24 h | — | 30 days |
| **Hearth Family Flat** · New | Residential | 2 | 5 | 4 | $5,250 | $172 / day | 24 h | — | 30 days |
| **Prairie Steel Garden** | Decor room | 1 | 6 | 11 | $725 | Free | 07:30–21:00 | 11:30–14:00 | 17 visits |
| **Wind Sculpture Court** · New | Decor room | 2 | 5 | 10 | $715 | Free | 07:30–21:30 | 11:30–14:00 | 19 visits |

### Hawaii

| Room | Type | Rank | Bays | Capacity | Build | Price | Hours | Peak | Visits or term |
|---|---|---:|---:|---:|---:|---|---|---|---|
| **Reef Field Office** · New | Office | 1 | 6 | 7 | $2,875 | $142 / day | 08:00–18:00 | — | 7 days |
| **Island Resort Design** · New | Office | 2 | 8 | 14 | $4,710 | $298 / day | 08:00–18:00 | — | 14 days |
| **Reef Board Shop** | Shop | 3 | 5 | 10 | $5,575 | $24.60 / sale | 07:30–19:00 | 08:00–10:30 | 25 visits |
| **Lei Makers’ Market** · New | Shop | 2 | 5 | 10 | $4,840 | $16.80 / sale | 06:30–19:30 | 08:00–10:30 | 30 visits |
| **Island Shave Ice** | Café | 1 | 5 | 14 | $3,710 | $6.80 / sale | 08:00–21:00 | 13:30–16:30 | 42 visits |
| **Kona Coffee Lanai** · New | Café | 2 | 4 | 12 | $3,830 | $8.40 / sale | 06:00–18:30 | 07:00–09:30 | 43 visits |
| **Poke Garden** | Restaurant | 2 | 5 | 16 | $6,240 | $13.80 / sale | 10:30–21:30 | 11:30–14:00 | 42 visits |
| **Banana Leaf Grill** · New | Restaurant | 5 | 6 | 20 | $9,890 | $24.90 / sale | 11:00–22:30 | 17:30–20:00 | 42 visits |
| **Coral Reef Gallery** | Leisure | 4 | 6 | 21 | $9,410 | $20.30 / ticket | 09:00–21:00 | 13:30–16:30 | 39 visits |
| **Island String Stage** · New | Leisure | 2 | 6 | 22 | $8,720 | $20.60 / ticket | 14:30–23:00 | 18:00–20:30 | 39 visits |
| **Beach Gear Rental** | Service | 1 | 5 | 9 | $1,480 | Free | 06:30–18:30 | 07:30–10:00 | 28 visits |
| **Dive Gear Desk** · New | Service | 1 | 4 | 8 | $1,210 | Free | 06:00–18:00 | 06:30–09:00 | 25 visits |
| **Lanai Resort Room** | Hotel | 4 | 6 | 2 | $4,960 | $297 / night | 24 h | — | 4 nights |
| **Orchid Canopy Suite** · New | Hotel | 4 | 6 | 4 | $6,120 | $349 / night | 24 h | — | 4 nights |
| **Island Veranda Home** | Residential | 2 | 5 | 4 | $4,680 | $166 / day | 24 h | — | 30 days |
| **Surfside Studio** · New | Residential | 1 | 4 | 2 | $4,095 | $144 / day | 24 h | — | 30 days |
| **Waterfall Garden** | Decor room | 3 | 6 | 12 | $915 | Free | 07:30–22:00 | 15:30–18:00 | 22 visits |
| **Lava Rock Garden** · New | Decor room | 1 | 5 | 10 | $620 | Free | 06:30–21:00 | 16:30–19:00 | 19 visits |
