# Company names

**Build → Offices → Company names** opens the picker in an empty tower. To rename an employer, select its office in the cutaway or under **Manage → Tenants & rooms → Tenants**, then choose **Company names**. The inspector preselects the current company and office type.

![A Law Firm in Tokyo with six Classic name suggestions and a custom name field](company-names.png)

## Choose a name

1. Check the tenant, floor range and company number at the top. Choose **Browse without a tenant** to try other industries. Switching away from a selected tenant’s office type clears the selection.
2. Choose **Global** or one of the 13 tower locations. Select a style and click **Shuffle** for another six suggestions.
3. Pick a suggestion or type your own. **Copy** puts the text in the name field on the clipboard. **Apply name** changes the selected company. **Cancel** discards your draft.

The simulation pauses while this window is open. Closing it returns you to your previous speed, including pause. You can browse as often as you like without reserving a name or changing the next signing.

| Style | How the picker chooses names |
|---|---|
| Auto | Mixes Classic and Modern suggestions with local choices when a region is selected |
| Modern | Uses contemporary brand names and terminology for the selected industry |
| Classic | Draws on established firms, surnames and industry terms |
| Local | Starts with place names from the selected location. Choose a city to enable this style |

### Set a naming location

The initial location matches your tower. The Civic Center tutorial uses Global. Locations include Tokyo, Osaka, Seoul, Dubai, Abu Dhabi, New York, Shanghai, Hong Kong, Beijing, Las Vegas, San Francisco, Chicago and Hawaii.

Changing the location in the picker previews suggestions. **Use for new tenants** saves that choice immediately, even if you later cancel a name edit. It affects future automatic names only. For example, a tower in Tokyo can use Chicago names while keeping the Tokyo skyline, schedules, transit network, current employers and prices.

### Custom names

Enter up to 40 Unicode characters, including at least one letter or number. The game trims leading and trailing spaces and combines repeated spaces. Line breaks, invisible controls and punctuation-only names are rejected.

**Iron Harbor Legal** and **IRON-Harbor Legal!** count as the same name. The picker explains a conflict and leaves the current spelling in place. A rename releases the old spelling. A departed company keeps its final name in the tower’s history, so a new employer cannot reuse it. Names are fictional. All suggestions and checks run offline and apply within this tower.

## Follow a company

![The Law Firm's new name appears on the upper floor and in the inspector](company-inspector.png)

The original small office and all [24 larger designs](OFFICES.md) receive a company number when a lease is signed. A vacant room has no company. A multi-storey office has one sign, one company and one lease. Narrow signs abbreviate long text. Open the inspector to read the full name.

Search for the employer in the tower finder or tenant directory. The name follows the company across renewals and moves. Renaming does not change rent, satisfaction, working hours, employees or travel plans. The number also connects rent receipts and tenancy notices to the right company after a move or a change of spelling.

Under **Manage**, open the office’s **Lease** or **Terms** tab for recent former employers. A replacement gets a new number at signing. Closing time leaves the name on the signed suite. Ending a lease removes the active name after the last employee leaves.

## Save compatibility

Each tower saves its ordered directory, naming seed and chosen location. Each office contract holds its company number. Existing large-office names carry over from the old room data. Original small offices keep the name that the previous inspector assigned to their lease number. A duplicate or invalid legacy name gets a replacement and a migration notice. The original text is retained in the company record. Existing cash entries keep their original descriptions and amounts.

Imported companies are linked once. Loading again reconnects those numbers and preserves the next automatic name. The loader rejects invalid directories, duplicate identities and inconsistent lease references before replacing an active game.

## Project notes

| Area | Files and responsibilities |
|---|---|
| Vocabulary | `vd_offices/companies.json` contains the 600 supplied CSV examples. Each of the 24 industry profiles has six Classic names, six Modern names and one example per location. The original office uses the Open-Plan profile. |
| Generation | `CompanyNames.cs` generates additional combinations, validates Unicode, compares names and handles saturated pools. A separate deterministic stream keeps preview pages independent of the simulation. |
| Identity and migration | `GameSession.Companies.cs`, `GameSession.CompanyPersistence.cs`, `BusinessState.cs` and the tenancy, reporting and finance code link employers to leases, receipts and notices. `Data/office-companies.json` preserves the old small-office rotation. |
| Godot | `Scripts/Main.CompanyNames.cs` implements the picker. The office cutaway, inspector, directory, search and financial displays read the same company number. |
| Testing | `CompanyGeneratorTests.cs`, `CompanyDirectoryTests.cs` and `Scripts/Main.CompanyTests.cs` cover styles, locations, stale edits, three renewals, transfers, conflicts, historical names, save recovery and two text sizes. |

The supplied reference described a standalone GDScript generator. This project implements the feature in the existing Godot .NET game using the CSV vocabulary. The exact sequence of names can differ from the standalone example.

Run `tools/verify.ps1` for the project regression suites. The focused Godot check uses `-- --construction-smoke --company-smoke`. Add `--company-capture` to a graphical run to regenerate these screenshots. The automated test leaves the system clipboard untouched.
