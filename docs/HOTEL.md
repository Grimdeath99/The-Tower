# Hotel

Open **Build → Hotel** beside Residential and Shops. The bed icon opens the guest room list. Press **J** to focus the Hotel Room card, then **Enter** to preview it. You can change J under **Settings → Controls & Camera**. An older shortcut already assigned to J takes priority.

[Build categories](hotel-home.png) · [Compact window](hotel-compact.png) · [Placement preview](hotel-preview.png)

![Hotel Room card with build cost, nightly rate and a shortcut to housekeeping](hotel-catalogue.png)

## Build a room

| Room | Rank | Bays × floors | Guests | Build cost | Daily upkeep | Starting nightly rate |
|---|---:|---:|---:|---:|---:|---:|
| Hotel Room | 1 | 3 × 1 | 1 | $20,000 | $35 | $380 |

1. Select **Hotel Room**. Point at three clear bays on a supported floor. The entrance is the leftmost bay. For an upper floor, start with a ground lobby and build the supporting floor first.
2. Click a valid site to pay the construction cost once. Browsing and previewing are free. **Esc** cancels the preview. Press it again to return to the categories. Switching categories also cancels a preview.
3. Give guests a route from a lobby on G. Check utility capacity, condition and cleanliness before opening. Use **Janitor Station ›** under **Housekeeping** to find the shared cleaning and repair facility in **Services**. The link leaves the build tool idle until you select a facility.

The catalogue has one guest room type, so Hotel opens directly to its card. **Catalogue filters** starts on **All ranks**. The starting rank unlocks this room. You can also press **R** and search for `hotel-room` or choose **Catalogue filters → All buildings** to find the same room. The lobby height tool stays in Rooms. Apartments and condominiums are under [Residential](RESIDENTIAL.md).

## Follow a stay

Select the built room in [Manage](MANAGE.md) and open **Booking** to check its guest, agreed rate and readiness.

- **Reserved** means a guest is on the way. Reservations start during booking hours from 14:00 to 23:00. The guest has 20 game minutes to arrive. An unpaid reservation holds the room.
- **Occupied** means the guest checked in and paid for both nights. At the starting rate that brings in **$760**. Changing the nightly rate affects new reservations. Guests keep their agreed rate.
- **Dirty** follows checkout, normally at 11:00 after the second night. A cleaner needs a staffed Janitor Station or Tower Service Center and a working route to the guest room. If the tower has Central Laundry, the next booking also waits for [clean linen](SERVICES.md#send-a-crew). If the room stays dirty, check **Manage → Building health → Active jobs**.
- **Cleaning** keeps the room off the market until the worker finishes. The room must pass the usual readiness checks before it can take another booking.

Saved districts keep the original `hotel-room` identifier, pending arrivals, payments and work in progress. Hotel rooms stay in the same Build category throughout a stay.
