# Room pricing

Open **Manage → Pricing**. Pick **Offices**, **Residential** or **Hotel**. You can also use the pricing action on a room, a guest booking or a lease renewal notice to jump to that unit. Each category has its own Build menu.

## Change a rate

1. Search for a type, occupant, status or location. Use **#12** to select unit 12 exactly. **By event** and **By type** switch the sort order.
2. Check the floor, bay, unit number and room image. **Signed** or **Agreed** shows the existing contract. **Base** is the construction default. **Listing** is the price currently advertised.
3. Enter a dollar amount, such as **215**, **$1,275** or **71.05**. The **80%**, **100%** and **120%** buttons fill in an amount based on the base price. The forecast updates while you type. Future demand, budgets and conditions can still change.
4. Press **Enter** in the field to update just this unit. To copy the amount across this building, check the status counts and any yellow warning, then choose **Apply to all of this type**. A search can hide some of the units included in that count.

The clock pauses during editing. Choosing another unit or tab loads its saved price. **Esc** or **Close** drops any unapplied amount and restores the previous clock speed. Applied changes stay in your current tower. Save the game to keep them between sessions.

## Three Standard Doubles

![A $215 draft for a Standard Double with two additional matches hidden by search](pricing-hotel.png)

One guest checked in at $200 per night. A second guest reserved at $200. The third Double is available. Search for the first guest, enter **215**, then choose **Apply to all of this type (3)**. All three Doubles now advertise $215. The existing guests still pay $400 each for their two-night stays. The next guest to reserve a Double pays $430 for two nights. A Standard Twin next door retains its own rate.

A guest pays for the whole stay once at check-in. The next event may be a check-in deadline or checkout. The forecast concerns a future booking when the room is ready. Housekeeping, repairs and reservations continue on their original schedules.

## Apartments and offices

![An apartment with a $71 listing, a signed rent and two vacant apartments of the same type](pricing-residential.png)

Set one One-Bedroom Apartment to **71** and press **Enter**. Its listing changes immediately. You can still copy that same amount to the other One-Bedroom Apartments. Existing households keep their daily rent until they accept a renewal. A declined renewal follows the usual move-out process.

[Office suites](renewal-offers.png) also charge by the day. The existing company, staff, term and accrued income are protected. A duplex or multi-storey suite appears once, including when you select an upper floor. Prices cover the entire unit regardless of people, floors, bays or beds.

## Condos

![Two One-Bedroom Condos for sale and one excluded owner record](pricing-condo.png)

A One-Bedroom Condo has a one-time sale price. An accepted offer keeps its agreed price. Changes to a pending listing only matter if the sale falls through. Select an owned condo to review its sale. Owned units earn no rent and stay out of bulk edits, including while a bought-back unit is being vacated.

## Limits and saves

- Amounts range from **$0** to **$92,233,720,368,547,758.07**. The game stores exact integer cents. Incorrect comma groups, negative amounts, overflows and more than two decimal places disable both actions. A valid high price can attract zero demand.
- A bulk edit includes every eligible built unit with the same design ID in this tower. Future construction keeps its base price. If a target is sold, removed, replaced or changed before submission, the game refreshes the list and changes no prices. Review it before applying again.
- Older towers retain exact prices, contracts, stay dates, ownership and payment history. An old operation with only an `askingPercent` tier of 80, 100 or 120 converts once using the original rounding rule. Saving writes the result in cents. Loading an earlier tower adds the [hotel catalogue](HOTEL_CATALOGUE.md) to Build. Rank gates still apply and your existing floor plan stays intact.

[Hotel](HOTEL.md) · [Residential](RESIDENTIAL.md) · [Offices](OFFICES.md) · [Manage](MANAGE.md)
