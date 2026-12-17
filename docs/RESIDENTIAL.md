# Residential

Open **Build → Residential** or press **H**. Choose **All**, **Rentals** or **Condominiums**. Search by name or use the star to save a favorite on this device. **Esc** cancels a preview. Press it again to return to the categories. For stays by reservation, open [Hotel](HOTEL.md).

[View all 33 furnished cutaways](residential-gallery.png) · [Manage existing rooms](MANAGE.md) · [Demolition and buybacks](DEMOLITION.md)

## Choose a home

Each unit takes **one household**. The people symbols in the gallery show the maximum. A couple can take a four-person flat. They make two commutes and bring two personal budgets. Spare beds generate no spending.

- **Four bays.** Two Micro Studios cost $18,560. With two leases they earn $671/day and cost $38.40/day in upkeep. One empty studio leaves $297.10/day after upkeep. A One-Bedroom Apartment costs $16,000 and earns $520/day after upkeep when leased. It can house a couple under one lease.
- **Two floors.** Reserve both rows before placing a Compact Maisonette, Family Duplex, Tower Townhouse, Salon Duplex or Sky Penthouse. Select the home from either level. The public door is on the lower left. Household members and assigned service staff use the internal stair. It provides no public shortcut.
- **Seven days of cash flow.** A Family Duplex at $850/day, with seven payments, costs the tower a net $34,215.10 over the first week. A Tower Townhouse sold for $33,000 costs a net $1,504.20 over that week. Both examples include construction and upkeep and exclude extra floors, repairs and later repurchase. Only the lease continues earning daily income.

## Fill, inspect and move

New households compare reachable homes at 18:00, 18:15, 18:30 and 18:45. They consider household size, tenure, price, travel and local conditions. **Five rentals and nine condos start above the default household limits** of $850/day and $33,000 respectively. Individual applicants can have smaller budgets. Existing districts retain their saved limits.

Open [**Manage → Pricing → Residential**](PRICING.md) to lower the daily rent or one-time sale price. You can also select a home on either floor and use its price action. **Apply to all of this type** changes matching listings only. A One-Bedroom Apartment and a One-Bedroom Condo have separate prices. For a sold condo, choose **View sale record** to see what the owner paid.

The inspector distinguishes assignment, physical presence and availability. An absent owner keeps the home, sleeping members count as present and cleaners remain staff. Look for route, utility, cleaning and maintenance issues if applications stop.

- **Rentals** have seven-day leases by default. Rent posts at midnight after move-in under the existing service and access rules. Changing the listing affects the next agreement or renewal.
- **Condominiums** earn one capital receipt on the first successful arrival. A reserved buyer keeps the accepted price. Buy back a sold condo at the recorded price and wait for departures before demolition.
- **Move household** in Manage transfers a rental household together. Choose a vacant rental or condo once everyone has left the tower, typically after noon and before 18:00. A transfer to a condo settles immediately. The same members return to their new address that evening. Finish any outstanding rent payments first.

## Proposal mapping and tuning

The 32 proposals add **31 definitions**. The One-Bedroom Apartment reuses the four-bay Studio Apartment (`studio`), its contract model and its original figures. Search also recognizes the old name. The original rank-1 Condominium (`condo`) remains a separate five-bay layout with two places, $40,000 construction, $20 daily upkeep and a $22,000 sale price. Its plan is `HKLTD`. Together there are **16 rentals and 17 condominiums**.

One design bay occupies one buildable bay. Each price index applies once to the whole unit. The reference amounts are $16,000 to build, $30 daily upkeep, $550 daily rent and $22,000 per sale. The tables show the resulting game amounts. The floor tool separately quotes any supporting spans.

### Rentals

| Home | Room ID | Rank | Bays × floors | People | Build | Upkeep/day | Rent/day | Plan | Preferences |
|---|---|---:|---:|---:|---:|---:|---:|---|---|
| Micro Studio | `micro-studio` | 1 | 2 × 1 | 1 | $9,280 | $19.20 | $335.50 | `KX` | access, shopping |
| Commuter Studio | `commuter-studio` | 1 | 3 × 1 | 2 | $12,800 | $23.70 | $451 | `HKD` | access |
| One-Bedroom Apartment | `studio` | 1 | 4 × 1 | 2 | $16,000 | $30 | $550 | `KTLD` | shopping |
| Twin Study Flat | `twin-study-flat` | 2 | 5 × 1 | 2 | $19,040 | $32.10 | $616 | `OKTDO` | quiet |
| Bunk-Room Family Flat | `bunk-room-family-flat` | 2 | 5 × 1 | 4 | $20,160 | $37.50 | $654.50 | `BKTLD` | shopping, services |
| Furnished Apartment | `furnished-apartment` | 2 | 5 × 1 | 2 | $22,080 | $41.70 | $731.50 | `HKLRD` | services, quiet |
| Home Office Apartment | `home-office-apartment` | 3 | 6 × 1 | 2 | $23,840 | $38.40 | $770 | `KTLIDO` | quiet |
| Three-Bedroom Family Flat | `three-bedroom-family-flat` | 3 | 7 × 1 | 6 | $26,400 | $52.20 | $830.50 | `BKTYLDB` | shopping, services |
| Artist’s Loft | `artists-loft` | 3 | 6 × 1 | 2 | $23,680 | $40.80 | $737 | `AKWALD` | quiet |
| Conservatory Apartment | `conservatory-apartment` | 4 | 7 × 1 | 3 | $29,440 | $59.10 | $907.50 | `PGKLDSP` | quiet, services |
| Music Room Apartment | `music-room-apartment` | 4 | 6 × 1 | 3 | $27,840 | $46.80 | $874.50 | `MKRSDL` | quiet |
| Maker’s Apartment | `makers-apartment` | 4 | 6 × 1 | 3 | $25,280 | $46.50 | $781 | `WKWSDT` | services |
| Compact Maisonette | `compact-maisonette` | 4 | 3 × 2 | 3 | $25,760 | $44.70 | $808.50 | `KUL/DUS` | access |
| Executive Apartment | `executive-apartment` | 5 | 7 × 1 | 2 | $33,920 | $55.20 | $1,061.50 | `HKLTIOD` | access, services |
| Family Duplex | `family-duplex` | 5 | 5 × 2 | 5 | $39,680 | $69.30 | $1,144 | `KTULY/DSUBR` | shopping, services |
| Sky Library Apartment | `sky-library-apartment` | 6 | 9 × 1 | 3 | $46,720 | $79.20 | $1,309 | `HKLRORDST` | quiet, services |

### Condominiums

| Home | Room ID | Rank | Bays × floors | People | Build | Upkeep/day | Sale | Plan | Preferences |
|---|---|---:|---:|---:|---:|---:|---:|---|---|
| Starter Condo | `starter-condo` | 2 | 3 × 1 | 1 | $12,640 | $22.20 | $15,840 | `KTS` | shopping |
| One-Bedroom Condo | `one-bedroom-condo` | 2 | 4 × 1 | 2 | $17,280 | $30.30 | $22,000 | `HKLD` | access |
| Compact Family Condo | `compact-family-condo` | 2 | 4 × 1 | 4 | $17,920 | $34.80 | $23,320 | `BKTD` | shopping, access |
| Split-Bedroom Condo | `split-bedroom-condo` | 3 | 5 × 1 | 3 | $21,280 | $36 | $27,280 | `SKLTD` | quiet |
| Book Nook Condo | `book-nook-condo` | 3 | 5 × 1 | 2 | $22,400 | $35.70 | $28,820 | `KRLDO` | quiet |
| Family Condo | `family-condo` | 3 | 6 × 1 | 5 | $24,960 | $44.70 | $30,800 | `BKTLSD` | shopping, services |
| Home Gym Condo | `home-gym-condo` | 3 | 6 × 1 | 3 | $26,560 | $49.20 | $32,340 | `KLFSDT` | access |
| Courtyard Condo | `courtyard-condo` | 4 | 7 × 1 | 4 | $31,520 | $60 | $38,940 | `PKLTDBP` | services, quiet |
| Chef’s Kitchen Condo | `chefs-kitchen-condo` | 4 | 7 × 1 | 3 | $30,880 | $54.90 | $37,180 | `HKKTTDS` | shopping |
| Multigenerational Condo | `multigenerational-condo` | 4 | 8 × 1 | 6 | $33,440 | $56.40 | $40,920 | `DSKLRSTD` | shopping, services |
| Tower Townhouse | `tower-townhouse` | 4 | 4 × 2 | 6 | $34,080 | $60.60 | $42,900 | `KULT/DUBB` | shopping, access |
| Gallery Residence | `gallery-residence` | 5 | 8 × 1 | 2 | $37,440 | $60.90 | $44,440 | `AKTLAWDR` | quiet |
| Winter Garden Residence | `winter-garden-residence` | 5 | 9 × 1 | 5 | $44,640 | $82.80 | $52,360 | `PGKTLDBSP` | quiet, services |
| Grand Family Residence | `grand-family-residence` | 6 | 10 × 1 | 7 | $50,560 | $86.10 | $59,620 | `BDKTLORDSH` | shopping, services |
| Salon Duplex | `salon-duplex` | 6 | 6 × 2 | 5 | $62,080 | $99.60 | $73,480 | `KMUTLP/DSUBRI` | quiet, services |
| Sky Penthouse | `sky-penthouse` | 7 | 7 × 2 | 4 | $77,120 | $123 | $88,880 | `KTLUGPP/DOHUIDR` | quiet, access, services |

## Layouts and assets

The companion catalogue was unavailable. The plans and soft preferences were reconstructed from the design descriptions. A slash separates the entrance level from the level above. Each letter occupies one bay, read left to right.

| Codes | Furnishings |
|---|---|
| K · H · L · T | Kitchen, entry storage, living area, dining table |
| X · D · S · B | Fold-down bed and desk, double bedroom, single bedroom, bunks |
| O · R · Y · P | Desk, reading nook, play space, planters |
| M · A · W · F | Piano, easel, workshop, exercise bike |
| U · I · G | Private stair, dressing room, glazed garden |

The game reads plans from `Data/construction.catalog.json` and prices from `Data/simulation.rules.json`. The two `TowerCanvas.Residential` scripts draw the furniture and place the game's resident sprites. The same art supplies the cards, previews and rooms. The gallery shows empty furnished interiors from the engine. Generate it in the project with the Godot flags `--headless --path . -- --construction-smoke --residential-smoke --residential-gallery` after building.

Existing room IDs, household members, saved balance limits, lease terms and ownership receipts carry forward. Construction and rules fingerprints are checked against the catalogue that originally wrote each save. Loading or looking at a home never creates a purchase or rent payment.
