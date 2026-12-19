# Services registry

[Services guide](SERVICES.md) · [Pixel art gallery](services-gallery.png)

The registry covers 24 facilities. Find the 18 public facilities in **Build → Services** and the [six crew facilities](#operations) in **Build → Utilities → Operations**. The Services menu also includes the Public Restroom under Convenience. Both Godot and headless simulation read the same embedded catalogue. Saves, favourites and ledger entries use the room ID. Use `ServiceCatalog.ResolvePackId` to translate an underscore alias or its dashed form. The aliases follow the room names in the supplied tables.

## Existing towers

**Janitor Station** uses the original Service Room (`service-room`). It opens with two workers. **Security Office** (`security-room`) starts with one officer. A second officer opens its second assistance slot. The original security coverage for 40 people remains separate from the count of active jobs.

Both depots retain their footprint, construction cost, fixed upkeep and daily pay. Janitor Station crews keep their original three-minute on-site service. Security staff spend 15 minutes on each new assistance order. This keeps old construction receipts, demolition refunds and jobs already in progress consistent. The simulator preserves edited staffing and prices on load. Internal jobs always pay zero in visitor fees.

## Reading the tables

Place the bottom-left bay first. Each new room needs a supported footprint, one utility slot and a round trip from an open ground lobby to its lower entrance. A multi-floor room occupies every level, with one construction charge and one refund. Its upper floors provide no through route. The two older depots retain their existing placement rules.

**Places** counts simultaneous clients or active jobs at full staffing. **Staff** gives the team needed for those places. The Tower Service Center assigns one coordinator and up to eight workers. **Line** counts additional waiting requests. Hours use local tower time. Minutes measure treatment, lessons or on-site work and exclude travel and waiting. Noise is a relative gameplay value.

All prices are in game dollars. Fees are per completed public visit. The Medical Center accepts free first aid as well as paid appointments. Daily upkeep excludes utilities and wages. Allow $60 a day per assigned worker, or $65 per Security Office officer.

### Healthcare

| Room | Import alias | Room ID | Rank | Bays × levels | Places / staff | Hours | Minutes | Line | Fee | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---:|---:|---:|---:|---:|---:|
| First Aid Room | `first_aid_room` | `first-aid-room` | 1 | 3 × 1 | 2 / 1 | 00:00–24:00 | 12 | 3 | Free | $950 | $44 | 2 |
| Dental Office | `dental_office` | `dental-office` | 3 | 4 × 1 | 3 / 2 | 08:00–18:00 | 40 | 4 | $24 | $3,200 | $92 | 4 |
| Eye Clinic | `eye_clinic` | `eye-clinic` | 3 | 4 × 1 | 3 / 2 | 09:00–19:00 | 25 | 4 | $17 | $2,900 | $83 | 2 |
| Family Clinic | `family_clinic` | `family-clinic` | 2 | 5 × 1 | 5 / 2 | 07:00–21:00 | 30 | 6 | $14 | $3,500 | $120 | 3 |
| Physiotherapy | `physiotherapy` | `physiotherapy` | 4 | 5 × 1 | 5 / 2 | 07:00–20:00 | 45 | 5 | $21 | $4,300 | $145 | 5 |
| Medical Center | `medical_center` | `medical-center` | 6 | 6 × 2 | 10 / 4 | 00:00–24:00 | 30 | 10 | $16 / free | $13,800 | $410 | 4 |

### Education

| Room | Import alias | Room ID | Rank | Bays × levels | Places / staff | Hours | Minutes | Line | Fee | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---:|---:|---:|---:|---:|---:|
| Daycare | `daycare` | `daycare` | 2 | 5 × 1 | 6 / 2 | 07:00–19:00 | 120 | 4 | $20 | $2,550 | $84 | 7 |
| Tutoring Room | `tutoring_room` | `tutoring-room` | 1 | 4 × 1 | 5 / 1 | 10:00–21:00 | 45 | 4 | $10 | $1,150 | $40 | 3 |
| Language School | `language_school` | `language-school` | 3 | 5 × 1 | 7 / 1 | 09:00–22:00 | 60 | 6 | $16 | $3,300 | $96 | 4 |
| Computer Lab | `computer_lab` | `computer-lab` | 3 | 5 × 1 | 6 / 1 | 08:00–22:00 | 30 | 4 | $8 | $3,100 | $98 | 4 |
| Art School | `art_school` | `art-school` | 4 | 6 × 1 | 8 / 2 | 09:00–20:00 | 75 | 5 | $19 | $4,650 | $137 | 5 |
| Continuing Education | `continuing_education` | `continuing-education` | 6 | 7 × 2 | 16 / 3 | 08:00–22:00 | 60 | 10 | $18 | $12,200 | $344 | 5 |

### Convenience

| Room | Import alias | Room ID | Rank | Bays × levels | Places / staff | Hours | Minutes | Line | Fee | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---:|---:|---:|---:|---:|---:|
| Information Desk | `information_desk` | `information-desk` | 1 | 3 × 1 | 2 / 1 | 06:00–23:00 | 5 | 4 | Free | $680 | $27 | 4 |
| Post Office | `post_office` | `post-office` | 2 | 4 × 1 | 3 / 2 | 08:00–19:00 | 10 | 5 | $4 | $1,900 | $62 | 5 |
| Parcel Lockers | `parcel_lockers` | `parcel-lockers` | 1 | 3 × 1 | 3 / 0 | 00:00–24:00 | 5 | 2 | $1 | $1,250 | $36 | 2 |
| Bank Branch | `bank_branch` | `bank-branch` | 3 | 5 × 1 | 4 / 2 | 09:00–17:00 | 15 | 5 | $7 | $3,600 | $110 | 4 |
| Laundromat | `laundromat` | `laundromat` | 2 | 5 × 1 | 6 / 1 | 06:00–23:00 | 35 | 4 | $6 | $2,400 | $90 | 8 |
| Civic Center | `civic_center` | `civic-center` | 5 | 6 × 2 | 8 / 4 | 08:00–18:00 | 20 | 8 | $8 | $8,900 | $278 | 6 |

### Operations

Press **U** and select **Operations** to build these depots. Use **Manage → Operations** for staffing and **Analytics → Services** for dispatch reports.

| Room | Import alias | Room ID | Rank | Bays × levels | Places / staff | Hours | Minutes | Line | Fee | Build | Daily | Noise |
|---|---|---|---:|:---:|:---:|:---:|---:|---:|---:|---:|---:|---:|
| Security Office | `security_office` | `security-room` | 1 | 3 × 1 | 2 / 2 | 00:00–24:00 | 15 | 4 | Free | $18,000 | $20 | 10 |
| Janitor Station | `janitor_station` | `service-room` | 1 | 3 × 1 | 2 / 2 | 00:00–24:00 | 3 | 5 | Free | $10,000 | $15 | 10 |
| Maintenance Shop | `maintenance_shop` | `maintenance-shop` | 2 | 5 × 1 | 3 / 3 | 00:00–24:00 | 30 | 6 | Free | $2,250 | $84 | 10 |
| Central Laundry | `central_laundry` | `central-laundry` | 3 | 5 × 1 | 3 / 3 | 05:00–23:00 | 45 | 6 | Free | $3,300 | $115 | 9 |
| Recycling Center | `recycling_center` | `recycling-center` | 2 | 4 × 1 | 2 / 2 | 06:00–22:00 | 20 | 5 | Free | $1,800 | $60 | 8 |
| Tower Service Center | `tower_service_center` | `tower-service-center` | 7 | 6 × 3 | 8 / 9 | 00:00–24:00 | 30 | 12 | Free | $17,200 | $490 | 8 |
