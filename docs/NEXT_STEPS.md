# Earlier engineering backlog

For the current playable features and the supplied design catalogue, see the [player guide](FEATURES.md) and [GDD coverage](GDD_COVERAGE.md).


The **transport placement, construction and editing milestone is complete under its disclosed provisional rules**. Complete units, symmetric room coexistence, compact cars and live elevator extension passed 301/301 cases, a clean build, seven Godot markers, review of all 30 final captures and fresh schema-9/transport-4 standalone acceptance. Previous activity evidence is historical. [TRANSPORT_PLACEMENT_REFERENCE.md](TRANSPORT_PLACEMENT_REFERENCE.md) separates primary evidence from selected provisional geometry.

1. **Reconcile the remaining original placement cases.** Keep the evidence for widths, clearance, tenant overlays, shared landings and extension pricing separate from project design choices. Every [escalator installation](TRANSPORT_PLACEMENT.md#building-escalators) carries passengers both ways. Capture accepted and rejected original actions before replacing these defaults with historical measurements. Do not redo the implemented compact installation or extent/landing/stop distinction; retain actual-input A–L coverage.
2. **Continue the later escalator-flow correction.** Add separate admission/occupants and safe closure/reversal while preserving existing activity routing, complete-unit placement and elevator dispatch. Unknown original willingness limits and lane arrangement remain explicit; they do not authorize invented values or an AI rewrite.
3. **Add supported operating controls and transport satisfaction.** Introduce evidence-backed delay/priority/standby controls and action-based discomfort/history through existing systems. Keep unknown span units, large/express naming, car passing and budget reset behavior unresolved rather than assuming SimTower rules.
4. **Keep wider scope unchanged.** Retain thirteen location/site gates, all seven ranks and 0–249/−1–−10 floors. Abu Dhabi stays Unknown; Hawaii docks remain optional/exclusive. Cinema/events/ads, parking/terminals, approved GDD/87-entry coverage and incidents remain separate backlogs. This correction does not authorize an AI or progression rewrite.
5. **Broaden production acceptance without relabeling scoped checks.** Full exported interaction, accessibility/recovery, production assets, fresh Git-checkout/machine reproduction and rendered FPS remain open. Previous scale measurements cover their declared source/workload; they do not certify every layout or the new placement source.

## Resume commands

From the repository root:

```powershell
dotnet build VerticalDistrict.sln
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release
dotnet run --project tests/VerticalDistrict.Geography.Tests -c Release
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- "Catalogue:"
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- "Product catalogue:"
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- "Retail:"
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-management.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
dotnet restore VerticalDistrict.Game.csproj
.\artifacts\windows\VerticalDistrict.exe
```

Read [TRANSPORT_PLACEMENT.md](TRANSPORT_PLACEMENT.md), [TRANSPORT_PLACEMENT_REFERENCE.md](TRANSPORT_PLACEMENT_REFERENCE.md), [PROJECT_STATUS.md](PROJECT_STATUS.md), [FEATURE_MATRIX.md](FEATURE_MATRIX.md) and [KNOWN_ISSUES.md](KNOWN_ISSUES.md). The previous [activity handoff](TRANSPORT_ACCESS.md), [bank/transfer handoff](ADVANCED_TRANSPORT.md) and [location matrix](LOCATION_TRANSPORT_MATRIX.md) retain their recorded versions. Current placement export passed; keep the executable, PCK and adjacent runtime files together when launching it.
