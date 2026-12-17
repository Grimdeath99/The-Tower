# Room pricing implementation

This report covers the earlier pricing release. The [expanded hotel guide](HOTEL.md) describes the current catalogue and booking rules.

[Player guide](PRICING.md) · [Hotel example](pricing-hotel.png) · [Apartment example](pricing-residential.png) · [Condo example](pricing-condo.png)

## How a price changes

1. `OpenPricing` in [Main.OfficeOffers.cs](../Scripts/Main.OfficeOffers.cs) opens one modal from Manage, room controls or renewal notices. The editor reads built parent rooms from the active game. An upper floor selects the same unit as its lower-floor entrance. Search affects visibility only.
2. [GameSession.OfficeOffers.cs](../src/VerticalDistrict.Core/Simulation/GameSession.OfficeOffers.cs) preserves the office entry points. Each offer captures its source session, tick, immutable operation, parent room ID, definition ID, agreement and status. Bulk submission reads the eligible set again, compares its identities and revisions, then changes only the asking amounts that differ. A mismatched set causes a refresh before any write.
3. [GameSession.RoomPricing.cs](../src/VerticalDistrict.Core/Simulation/GameSession.RoomPricing.cs) previews the selected unit against current conditions. A rental candidate is evaluated against the current competing listings. The other units in a proposed bulk change have their own demand. A preview consumes no random draws. Guest budgets are checked before multiplying a rate by the length of stay.
4. Approval writes exact cents to `RoomOperation.PriceMinor`. Applying a price never posts a ledger entry. A lease stores `AgreedRentMinor`, a reservation stores `AgreedNightlyPriceMinor` and a sale stores `AgreedPriceMinor`. The usual simulation events collect each payment.

## Compatibility

The host writes signed 64-bit cents directly with System.Text.Json. The maximum listing is $92,233,720,368,547,758.07. Signed commitments still obey wallet and demand limits. An operation with only a legacy `askingPercent` of 80, 100 or 120 is upgraded at load time. The existing percentage helper supplies the original rounding. A malformed tier fails validation. Exact prices stay exact on subsequent saves.

The construction catalogue now contains 208 designs. The new `BeforeHotelTypes` fingerprint projection validates the previous 206 designs and their business rules. The frozen [pre-expansion save](../tests/VerticalDistrict.Persistence.Tests/Fixtures/schema10-before-hotel-types.json) includes a guest who paid $760 and a subsequent $270 listing. Its original guest, receipts and timeline survive the upgrade. The game writes current fingerprints the next time it saves.

## Integration limits

- Standard Double and Standard Twin have separate definition IDs, with a starting rate of $200 per room per night. Both reuse the three-bay Hotel Room PNGs, single-guest capacity and two-night booking policy. The original room keeps its $380 base rate.
- The host settles the full stay at check-in. It has no separate hotel deposit, stay extension or guest transfer command. Repricing leaves existing dates, payments and housekeeping intact.
- The companion Godot sample was unavailable in the workspace. The editor and tests operate on the main C# game's placed rooms and billing records.

## Reproducing the checks

- `tools/verify.ps1` runs the integrated build, seven .NET suites and the Godot scene checks. The hotel smoke test requires the `ROOM_PRICING_PASS` marker. The office scenario checks keyboard handling, scroll position, focus restoration and pause behavior.
- [RoomPricingCases.cs](../tests/VerticalDistrict.Management.Tests/RoomPricingCases.cs) covers exact amounts, renewal billing, sales, reservations, stale membership and percentage migration. [Main.RoomPricingTests.cs](../Scripts/Main.RoomPricingTests.cs) exercises the actual Godot editor and reopens saved sessions. Run Godot with `-- --construction-smoke --hotel-smoke --pricing-captures` to refresh the three pricing screenshots in the artifacts folder.
- `tools/export-windows.ps1` builds the standalone Windows game and checks pricing again in the exported executable.

## Verified build

The seven .NET suites passed 540 checks, including 227 management cases and 107 persistence cases. The separate Tokyo progression run reached rank 7. All 18 Godot scenarios passed in both the project and the exported Windows game, including the pricing editor, room sprites, office renewals and booking lifecycle.

[Windows x64 ZIP](../artifacts/VerticalDistrict-Room-Pricing-Windows-x64.zip) contains 332 files, each checked against the exported folder with SHA-256. The archive digest is `12b8d6388eba26e027cf85b1857af4c8707ef6bda619fa0bab9d736f614c3756`.

## Files changed

### Data

[construction.catalog.json](../Data/construction.catalog.json)

### Project root

[README.md](../README.md)

### Scripts

[DistrictIcons.cs](../Scripts/DistrictIcons.cs) · [Main.AnalyticsOverview.cs](../Scripts/Main.AnalyticsOverview.cs) · [Main.Catalogue.cs](../Scripts/Main.Catalogue.cs) · [Main.HotelTests.cs](../Scripts/Main.HotelTests.cs) · [Main.Manage.cs](../Scripts/Main.Manage.cs) · [Main.ManageActions.cs](../Scripts/Main.ManageActions.cs) · [Main.ManageDetails.cs](../Scripts/Main.ManageDetails.cs) · [Main.ManageDirectory.cs](../Scripts/Main.ManageDirectory.cs) · [Main.ManageRoomTabs.cs](../Scripts/Main.ManageRoomTabs.cs) · [Main.Management.cs](../Scripts/Main.Management.cs) · [Main.ManagementLoop.cs](../Scripts/Main.ManagementLoop.cs) · [Main.OfficeOffers.cs](../Scripts/Main.OfficeOffers.cs) · [Main.PropertyPanel.cs](../Scripts/Main.PropertyPanel.cs) · [Main.RoomPresentation.cs](../Scripts/Main.RoomPresentation.cs) · [Main.RoomPricingTests.cs](../Scripts/Main.RoomPricingTests.cs) · [Main.RoomPricingTests.cs.uid](../Scripts/Main.RoomPricingTests.cs.uid) · [RoomSprites.cs](../Scripts/RoomSprites.cs) · [TowerCanvas.Artwork.cs](../Scripts/TowerCanvas.Artwork.cs) · [TowerCanvas.Interiors.cs](../Scripts/TowerCanvas.Interiors.cs) · [TowerCanvas.Occupants.cs](../Scripts/TowerCanvas.Occupants.cs) · [TowerCanvas.RoomActivity.cs](../Scripts/TowerCanvas.RoomActivity.cs) · [TowerCanvas.RoomStates.cs](../Scripts/TowerCanvas.RoomStates.cs) · [TowerCanvas.Scenery.cs](../Scripts/TowerCanvas.Scenery.cs)

### docs

[FEATURES.md](../docs/FEATURES.md) · [HOTEL.md](../docs/HOTEL.md) · [MANAGE.md](../docs/MANAGE.md) · [OFFICES.md](../docs/OFFICES.md) · [PRICING.md](../docs/PRICING.md) · [PRICING_IMPLEMENTATION.md](../docs/PRICING_IMPLEMENTATION.md) · [PROJECT_STATUS.md](../docs/PROJECT_STATUS.md) · [RESIDENTIAL.md](../docs/RESIDENTIAL.md) · [ROOM_SPRITES.md](../docs/ROOM_SPRITES.md) · [hotel-catalogue.png](../docs/hotel-catalogue.png) · [hotel-compact.png](../docs/hotel-compact.png) · [hotel-home.png](../docs/hotel-home.png) · [hotel-preview.png](../docs/hotel-preview.png) · [manage-renewal.png](../docs/manage-renewal.png) · [pricing-condo.png](../docs/pricing-condo.png) · [pricing-hotel.png](../docs/pricing-hotel.png) · [pricing-residential.png](../docs/pricing-residential.png) · [renewal-offers.png](../docs/renewal-offers.png)

### src/VerticalDistrict.Core

[ContentCatalog.cs](../src/VerticalDistrict.Core/ContentCatalog.cs) · [HotelRoomTypes.cs](../src/VerticalDistrict.Core/HotelRoomTypes.cs)

### src/VerticalDistrict.Core/Persistence

[ConstructionSnapshot.cs](../src/VerticalDistrict.Core/Persistence/ConstructionSnapshot.cs)

### src/VerticalDistrict.Core/Simulation

[GameSession.Activity.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Activity.cs) · [GameSession.Businesses.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Businesses.cs) · [GameSession.Commands.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Commands.cs) · [GameSession.ConditionAnalytics.cs](../src/VerticalDistrict.Core/Simulation/GameSession.ConditionAnalytics.cs) · [GameSession.FinancePersistence.cs](../src/VerticalDistrict.Core/Simulation/GameSession.FinancePersistence.cs) · [GameSession.Housing.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Housing.cs) · [GameSession.ManagementPersistence.cs](../src/VerticalDistrict.Core/Simulation/GameSession.ManagementPersistence.cs) · [GameSession.OfficeOffers.cs](../src/VerticalDistrict.Core/Simulation/GameSession.OfficeOffers.cs) · [GameSession.OwnershipPersistence.cs](../src/VerticalDistrict.Core/Simulation/GameSession.OwnershipPersistence.cs) · [GameSession.Persistence.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Persistence.cs) · [GameSession.RoomPricing.cs](../src/VerticalDistrict.Core/Simulation/GameSession.RoomPricing.cs) · [GameSession.Satisfaction.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Satisfaction.cs) · [GameSession.Tenancy.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Tenancy.cs) · [GameSession.Wallets.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Wallets.cs) · [RoomPresentation.cs](../src/VerticalDistrict.Core/Simulation/RoomPresentation.cs) · [SimulationRules.cs](../src/VerticalDistrict.Core/Simulation/SimulationRules.cs) · [WalletState.cs](../src/VerticalDistrict.Core/Simulation/WalletState.cs)

### tests/VerticalDistrict.Core.Tests

[LeisureTests.cs](../tests/VerticalDistrict.Core.Tests/LeisureTests.cs) · [OfficeRegistryTests.cs](../tests/VerticalDistrict.Core.Tests/OfficeRegistryTests.cs) · [ServicesRegistryTests.cs](../tests/VerticalDistrict.Core.Tests/ServicesRegistryTests.cs)

### tests/VerticalDistrict.Management.Tests

[DemolitionSafetyCases.cs](../tests/VerticalDistrict.Management.Tests/DemolitionSafetyCases.cs) · [CatalogueCases.cs](../tests/VerticalDistrict.Management.Tests/CatalogueCases.cs) · [OwnershipCases.cs](../tests/VerticalDistrict.Management.Tests/OwnershipCases.cs) · [Program.cs](../tests/VerticalDistrict.Management.Tests/Program.cs) · [RoomPricingCases.cs](../tests/VerticalDistrict.Management.Tests/RoomPricingCases.cs)

### tests/VerticalDistrict.Persistence.Tests

[CatalogueMigration.cs](../tests/VerticalDistrict.Persistence.Tests/CatalogueMigration.cs) · [OwnershipPersistenceCases.cs](../tests/VerticalDistrict.Persistence.Tests/OwnershipPersistenceCases.cs)

### tests/VerticalDistrict.Persistence.Tests/Fixtures

[README.md](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md) · [schema10-before-hotel-types.json](../tests/VerticalDistrict.Persistence.Tests/Fixtures/schema10-before-hotel-types.json)

### tests/VerticalDistrict.Simulation.Tests

[Program.cs](../tests/VerticalDistrict.Simulation.Tests/Program.cs) · [RoomPresentationCases.cs](../tests/VerticalDistrict.Simulation.Tests/RoomPresentationCases.cs)

### tools

[export-windows.ps1](../tools/export-windows.ps1) · [verify.ps1](../tools/verify.ps1)
