# Hotel design catalogue

[How to run a hotel](HOTEL.md) · [Service guide](HOTEL_SERVICES.md) · [All cutaways](hotel-gallery.png) · [Night and turnover states](hotel-night.png)

**Build → Hotel** lists 33 items. The 32 proposals below reuse two existing IDs and add 30 new ones. The original **Hotel Room** (`hotel-room`) remains a separate three-bay, single-guest room at $380 per night. Old saves keep that room and any signed rates.

## Room and suite prices

Base upkeep is daily. Each rate covers a whole unit for one night, including multi-storey suites. The last column gives active cleaning minutes before travel or interruptions. The quoted length is the usual offer for an automatic booking. The calendar accepts a stay from 1 to 30 nights if the party can afford it.

### Guest Rooms

| Design | Stable ID | Rank | Bays × floors | Beds | Guests | Build | Upkeep | Nightly | Nights | Clean |
|---|---|---:|---|---|---:|---:|---:|---:|---:|---:|
| Compact Single | `hotel-compact-single` | 3 | 1 × 1 | 1 single | 1 | $10,800 | $21.35 | $118 | 2 | 15 |
| Economy Double | `hotel-economy-double` | 3 | 2 × 1 | 1 double | 2 | $15,200 | $27.30 | $160 | 2 | 18 |
| Standard Double | `hotel-standard-double` | 3 | 3 × 1 | 1 double | 2 | $20,000 | $35 | $200 | 2 | 25 |
| Standard Twin | `hotel-standard-twin` | 3 | 3 × 1 | 2 singles | 2 | $20,000 | $35 | $200 | 2 | 28 |
| Business Single | `hotel-business-single` | 3 | 3 × 1 | 1 single | 1 | $20,800 | $32.90 | $212 | 1 | 21 |
| Step-Free Double | `hotel-step-free-double` | 3 | 4 × 1 | 1 double | 2 | $24,000 | $38.15 | $200 | 2 | 30 |
| Triple Room | `hotel-triple-room` | 3 | 4 × 1 | 3 singles | 3 | $25,600 | $45.50 | $274 | 2 | 34 |
| Group Bunk Room | `hotel-group-bunk-room` | 3 | 4 × 1 | 3 bunk pairs | 6 | $27,600 | $57.05 | $304 | 1 | 48 |
| Family Room | `hotel-family-room` | 3 | 4 × 1 | 1 double + 1 bunk pair | 4 | $28,400 | $50.05 | $290 | 3 | 38 |
| Extended-Stay Studio | `hotel-extended-stay-studio` | 3 | 5 × 1 | 1 double | 2 | $34,200 | $55.30 | $298 | 5 | 44 |
| Business King | `hotel-business-king` | 3 | 4 × 1 | 1 king | 2 | $32,200 | $52.15 | $332 | 2 | 32 |
| Quiet Garden Room | `hotel-quiet-garden-room` | 3 | 4 × 1 | 1 double | 2 | $30,400 | $51.45 | $306 | 2 | 31 |
| Connecting Family Room | `hotel-connecting-family-room` | 4 | 6 × 1 | 3 singles + 1 double | 5 | $42,200 | $70.35 | $398 | 2 | 53 |
| Deluxe King | `hotel-deluxe-king` | 4 | 5 × 1 | 1 king | 2 | $39,600 | $65.45 | $410 | 2 | 38 |
| Panorama King | `hotel-panorama-king` | 5 | 5 × 1 | 1 king | 2 | $44,000 | $67.55 | $452 | 2 | 42 |
| Executive Club Room | `hotel-executive-club-room` | 5 | 5 × 1 | 1 king | 2 | $49,000 | $76.65 | $492 | 2 | 45 |

### Suites

| Design | Stable ID | Rank | Bays × floors | Beds | Guests | Build | Upkeep | Nightly | Nights | Clean |
|---|---|---:|---|---|---:|---:|---:|---:|---:|---:|
| Junior Suite | `hotel-junior-suite` | 3 | 4 × 1 | 1 double | 2 | $32,200 | $52.50 | $342 | 2 | 36 |
| One-Bedroom Suite | `hotel-one-bedroom-suite` | 4 | 5 × 1 | 1 single + 1 double | 3 | $38,600 | $62.30 | $392 | 2 | 43 |
| Family Suite | `hotel-family-suite` | 4 | 6 × 1 | 2 singles + 1 double + 1 bunk pair | 6 | $49,600 | $83.30 | $506 | 3 | 60 |
| Executive Suite | `hotel-executive-suite` | 5 | 5 × 1 | 1 single + 1 king | 3 | $53,400 | $82.95 | $550 | 2 | 48 |
| Spa Suite | `hotel-spa-suite` | 5 | 5 × 1 | 1 king | 2 | $57,200 | $98.35 | $578 | 2 | 56 |
| Duplex Suite | `hotel-duplex-suite` | 5 | 3 × 2 | 2 singles + 1 double | 4 | $54,400 | $85.40 | $554 | 2 | 55 |
| Presidential Suite | `hotel-presidential-suite` | 6 | 5 × 2 | 2 singles + 1 double + 1 king | 6 | $98,200 | $149.80 | $924 | 2 | 80 |
| Seven-Star Sky Suite | `hotel-seven-star-sky-suite` | 7 | 6 × 2 | 1 double + 1 king | 4 | $127,600 | $189.35 | $1,208 | 2 | 95 |

### Hotel Services

| Facility | Stable ID | Rank | Bays × floors | Build | Upkeep | Staff | Coverage |
|---|---|---:|---|---:|---:|---:|---|
| Hotel Reception | `hotel-reception` | 3 | 2 × 1 | $20,600 | $32.20 | 2 | 24 desk actions per hour |
| Housekeeping Station | `hotel-housekeeping` | 3 | 2 × 1 | $18,400 | $29.05 | 3 | 3 concurrent cleaning jobs |
| Luggage Storage | `hotel-luggage` | 3 | 2 × 1 | $11,200 | $14.70 | 1 | 24 guest parties at once |
| Hotel Linen and Laundry | `hotel-laundry` | 3 | 2 × 1 | $22,400 | $36.05 | 1 | 12 sets per hour, 40 clean sets stored |
| Concierge Desk | `hotel-concierge` | 3 | 2 × 1 | $17,000 | $22.40 | 1 | 8 requests per hour |
| Guest Breakfast Room | `hotel-breakfast` | 3 | 5 × 1 | $37,200 | $57.75 | 3 | 24 seats, 32 meals per hour |
| Room Service Pantry | `hotel-pantry` | 4 | 2 × 1 | $25,000 | $36.05 | 2 | 12 orders prepared per hour |
| Executive Club Lounge | `hotel-lounge` | 5 | 5 × 1 | $48,400 | $71.40 | 2 | 16 guests at once |

## Tuning and placement

- **Standard Double** sets the reference at $20,000 construction, $35 daily upkeep and $200 per occupied night. Each other column uses its own percentage of that reference and rounds once in cents. Standard Twin retains the same prices as Standard Double for compatibility. Two separate beds increase the cleaning time from 25 to 28 minutes.
- The game uses integer grid bays. Four design bays fit the three-bay Standard Double footprint. The Compact Single occupies one bay, so a pair fits beside a one-bay gap. A Step-Free Double uses four bays. A full-size Sky Suite needs six bays on each of two floors.
- The two existing standard designs now support parties of two. Older bookings retain the party they originally served. The Connecting Family Room is one unit. All three double-storey suites have one ground entrance, private internal circulation and a single cleaning job.
- Hotel staff receive $12 per person per day in addition to base upkeep. At full staffing the cost of Hotel Reception is $56.20 a day. The pantry charges $20 per delivered order. Included breakfast uses the daily meal allowance.
- Every design uses the existing seven tower ranks in all 13 locations. Rank 7 unlocks the Sky Suite. You can earn that rank with other hotel designs.

The source catalogue is `vd_hotel/Vertical_District_Hotel_Catalogue.json`. Its furnishing strings start with the entrance level. The width field is the actual placement footprint in the game. Rooms share design data, while bookings, rates, service jobs, and occupancy are tracked by the placed unit.
