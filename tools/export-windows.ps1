[CmdletBinding()]
param(
    [string] $GodotPath,
    [string] $TemplateArchivePath,
    [switch] $AllowDownloads,
    [switch] $PrepareTemplatesOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$toolchain = . (Join-Path $PSScriptRoot 'setup.ps1') -GodotPath $GodotPath
$repositoryRoot = $toolchain.RepositoryRoot
$templateVersion = '4.7.2.stable.mono'
$runtimeVersion = '8.0.28'
$templateRoot = Join-Path $repositoryRoot ".build/templates/$templateVersion"
$templateDownload = 'https://downloads.godotengine.org/?flavor=stable&platform=templates&slug=mono_export_templates.tpz&version=4.7.2'
$requiredTemplates = @('windows_debug_x86_64.exe', 'windows_debug_x86_64_console.exe', 'windows_release_x86_64.exe', 'windows_release_x86_64_console.exe')
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Write-ProcessLog {
    param([string] $Path, $Result)
    $text = $Result.StandardOutput + [Environment]::NewLine + $Result.StandardError
    [System.IO.File]::WriteAllText($Path, $text, $utf8)
    $text
}

function Assert-NoEngineErrors {
    param([string] $Text, [string] $Context)
    $errors = @($Text -split '\r?\n' | Where-Object {
        $_ -match '(?i)^\s*(SCRIPT ERROR:|ERROR:)|CONSTRUCTION_SMOKE_FAIL|Unhandled exception|Build FAILED' -and
        $_ -notmatch '^\s*ERROR: Failed to read the root certificate store\.\s*$'
    } | Select-Object -Unique)
    if ($errors.Count -gt 0) { throw "$Context failed: $($errors -join [Environment]::NewLine)" }
}

function Invoke-ExportEngineProcess {
    param([string] $Executable, [string[]] $Arguments, [string] $WorkingDirectory, [int] $TimeoutSeconds = 180)
    $quotedArguments = foreach ($argument in $Arguments) {
        $quoted = [regex]::Replace($argument, '(\\*)"', '$1$1\"')
        $quoted = [regex]::Replace($quoted, '(\\+)$', '$1$1')
        '"' + $quoted + '"'
    }
    $startInfo = New-Object System.Diagnostics.ProcessStartInfo
    $startInfo.FileName = $Executable
    $startInfo.Arguments = $quotedArguments -join ' '
    $startInfo.WorkingDirectory = $WorkingDirectory
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    # The editor writes settings, profiler files, and publish logs while exporting.
    # Override these paths for this child process only; the user's profile stays untouched.
    foreach ($profilePart in @(@('APPDATA', 'roaming'), @('LOCALAPPDATA', 'local'))) {
        $profileDirectory = Join-Path $repositoryRoot ('.build/export-profile/' + $profilePart[1])
        [void] [System.IO.Directory]::CreateDirectory($profileDirectory)
        $startInfo.EnvironmentVariables[$profilePart[0]] = $profileDirectory
    }
    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $startInfo
    try {
        if (-not $process.Start()) { throw "Could not start $Executable." }
        $stdoutTask = $process.StandardOutput.ReadToEndAsync()
        $stderrTask = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
            $process.Kill()
            [void] $process.WaitForExit(5000)
            throw "Export process exceeded $TimeoutSeconds seconds: $Executable"
        }
        [pscustomobject]@{
            ExitCode = $process.ExitCode
            StandardOutput = $stdoutTask.GetAwaiter().GetResult()
            StandardError = $stderrTask.GetAwaiter().GetResult()
        }
    }
    finally { $process.Dispose() }
}

Push-Location -LiteralPath $repositoryRoot
try {
    [void] [System.IO.Directory]::CreateDirectory((Join-Path $repositoryRoot '.build/templates'))
    [System.IO.File]::WriteAllText((Join-Path $repositoryRoot '.build/.gdignore'), '', $utf8)
    if ([string]::IsNullOrWhiteSpace($TemplateArchivePath)) {
        $TemplateArchivePath = Join-Path $repositoryRoot '.build/templates/Godot_v4.7.2-stable_mono_export_templates.tpz'
    }
    $TemplateArchivePath = [System.IO.Path]::GetFullPath($TemplateArchivePath)
    $missing = @($requiredTemplates | Where-Object { -not (Test-Path -LiteralPath (Join-Path $templateRoot $_) -PathType Leaf) })
    if ($missing.Count -gt 0) {
        if (-not (Test-Path -LiteralPath $TemplateArchivePath -PathType Leaf)) {
            if (-not $AllowDownloads) {
                throw "Missing Godot $templateVersion export templates. Run with -AllowDownloads or provide -TemplateArchivePath for the official .NET TPZ archive. No global template installation is required."
            }
            $downloadPart = Join-Path $repositoryRoot '.build/templates/Godot_v4.7.2-stable_mono_export_templates.tpz.download'
            Write-Host 'Downloading the official matching .NET templates into this workspace...'
            & curl.exe --location --fail --silent --show-error --connect-timeout 20 --max-time 600 --output $downloadPart $templateDownload
            if ($LASTEXITCODE -ne 0) { throw "Official template download failed (curl exit $LASTEXITCODE). Existing extracted templates were preserved." }
            $TemplateArchivePath = Join-Path $repositoryRoot '.build/templates/Godot_v4.7.2-stable_mono_export_templates.tpz'
            Move-Item -LiteralPath $downloadPart -Destination $TemplateArchivePath -Force
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [System.IO.Compression.ZipFile]::OpenRead($TemplateArchivePath)
        try {
            $versionEntry = $archive.GetEntry('templates/version.txt')
            if ($null -eq $versionEntry) { throw 'Template archive has no templates/version.txt.' }
            $versionReader = New-Object System.IO.StreamReader($versionEntry.Open())
            try { $archiveVersion = $versionReader.ReadToEnd().Trim() } finally { $versionReader.Dispose() }
            if ($archiveVersion -ne $templateVersion) { throw "Expected template $templateVersion; archive contains $archiveVersion." }
            [void] [System.IO.Directory]::CreateDirectory($templateRoot)
            foreach ($name in $requiredTemplates) {
                $entry = $archive.GetEntry("templates/$name")
                if ($null -eq $entry) { throw "Template archive lacks templates/$name." }
                # Extract only this explicit filename list; archive paths never choose destinations.
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $templateRoot $name), $true)
            }
            [System.IO.File]::WriteAllText((Join-Path $templateRoot 'version.txt'), $archiveVersion, $utf8)
        }
        finally { $archive.Dispose() }
        $archiveHash = (Get-FileHash -LiteralPath $TemplateArchivePath -Algorithm SHA256).Hash
        [System.IO.File]::WriteAllText((Join-Path $templateRoot 'SOURCE.txt'), "Official source: $templateDownload`r`nLocal archive SHA256: $archiveHash`r`nVersion: $templateVersion`r`n", $utf8)
    }
    foreach ($name in @('windows_debug_x86_64.exe', 'windows_release_x86_64.exe')) {
        $versionCheck = Invoke-VerticalDistrictProcess -Executable (Join-Path $templateRoot $name) -Arguments @('--version') -WorkingDirectory $repositoryRoot -TimeoutSeconds 15
        if ($versionCheck.ExitCode -ne 0 -or $versionCheck.StandardOutput.Trim() -ne $toolchain.EngineVersion) {
            throw "Export template $name does not match engine $($toolchain.EngineVersion): $($versionCheck.StandardOutput.Trim())"
        }
    }
    Write-Host "Verified local Windows x86_64 templates: $templateRoot"
    if ($PrepareTemplatesOnly) { return }

    # Dynamic texture paths cannot be discovered through scene dependencies.
    $preset = [IO.File]::ReadAllText((Join-Path $repositoryRoot 'export_presets.cfg'))
    if ($preset.Contains('export_filter="resources"')) {
        foreach ($sheet in @('stairs.png', 'stairs-2.png', 'stairs-3.png', 'escalator.png', 'escalator-2.png', 'escalator-3.png', 'escalator-narrow.png', 'escalator-side.png', 'sky-transfers.png')) {
            if (!$preset.Contains('"res://Assets/Cutaway/' + $sheet + '"') -or
                !(Test-Path -LiteralPath (Join-Path $repositoryRoot ('Assets/Cutaway/' + $sheet)) -PathType Leaf)) {
                throw "Missing transport sprite in the project or export_presets.cfg - $sheet"
            }
        }
        $roomSheets = [IO.File]::ReadAllText((Join-Path $repositoryRoot 'Assets/Rooms/frames.json')) | ConvertFrom-Json
        foreach ($entry in $roomSheets.PSObject.Properties) {
            foreach ($sheet in $entry.Value.sheets) {
                if (!$preset.Contains('"res://Assets/Rooms/' + $sheet + '"')) {
                    throw "Missing room sprite in export_presets.cfg for $($entry.Name) - $sheet"
                }
            }
        }
    }

    $artifactsRoot = Join-Path $repositoryRoot 'artifacts'
    $publishedExportRoot = Join-Path $artifactsRoot 'windows'
    $exportRoot = Join-Path $artifactsRoot ('.windows-staging-' + [Guid]::NewGuid().ToString('N'))
    [void] [System.IO.Directory]::CreateDirectory($exportRoot)
    # Godot publishes a self-contained .NET application. A clean machine may need
    # the matching Microsoft runtime pack in addition to Godot's bundled packages.
    $runtimeFeed = Join-Path $repositoryRoot '.build/templates/runtime-packages'
    [void] [System.IO.Directory]::CreateDirectory($runtimeFeed)
    foreach ($runtimePackage in @('microsoft.netcore.app.runtime.win-x64', 'microsoft.windowsdesktop.app.runtime.win-x64', 'microsoft.aspnetcore.app.runtime.win-x64')) {
        $runtimeFile = Join-Path $runtimeFeed "$runtimePackage.$runtimeVersion.nupkg"
        $cachedPackage = Join-Path $repositoryRoot ".nuget/packages/$runtimePackage/$runtimeVersion"
        if ($AllowDownloads -and -not (Test-Path -LiteralPath $runtimeFile -PathType Leaf) -and -not (Test-Path -LiteralPath $cachedPackage -PathType Container)) {
            $runtimeUrl = "https://api.nuget.org/v3-flatcontainer/$runtimePackage/$runtimeVersion/$runtimePackage.$runtimeVersion.nupkg"
            Write-Host "Caching official Microsoft runtime package $runtimePackage $runtimeVersion..."
            & curl.exe --location --fail --silent --show-error --connect-timeout 20 --max-time 180 --output ($runtimeFile + '.download') $runtimeUrl
            if ($LASTEXITCODE -ne 0) { throw "Official Microsoft runtime download failed for $runtimePackage." }
            Move-Item -LiteralPath ($runtimeFile + '.download') -Destination $runtimeFile
        }
    }
    $restoreArguments = @('restore', 'VerticalDistrict.Game.csproj', '--runtime', 'win-x64', '--source', $toolchain.PackageFeed, '--source', $runtimeFeed)
    $restore = Invoke-VerticalDistrictProcess -Executable $toolchain.DotnetPath -Arguments $restoreArguments -WorkingDirectory $repositoryRoot -TimeoutSeconds 180
    $restoreText = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-restore.log') -Result $restore
    if ($restore.ExitCode -ne 0) { throw "Export runtime restore failed. See artifacts/export-restore.log. On a clean cache use -AllowDownloads to fetch Microsoft's runtime packages from NuGet." }

    Write-Host 'Building the game and simulation in ExportRelease configuration...'
    $build = Invoke-VerticalDistrictProcess -Executable $toolchain.DotnetPath -Arguments @('build', 'VerticalDistrict.Game.csproj', '--configuration', 'ExportRelease', '--nologo') -WorkingDirectory $repositoryRoot -TimeoutSeconds 180
    $buildText = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-build.log') -Result $build
    if ($build.ExitCode -ne 0) { throw 'ExportRelease build failed. See artifacts/export-build.log.' }
    Assert-NoEngineErrors -Text $buildText -Context 'ExportRelease build'

    $executable = Join-Path $exportRoot 'VerticalDistrict.exe'
    Write-Host 'Exporting Windows Desktop with the matching .NET release template...'
    $export = Invoke-ExportEngineProcess -Executable $toolchain.GodotPath -Arguments @('--headless', '--path', $repositoryRoot, '--export-release', 'Windows Desktop', $executable) -WorkingDirectory $repositoryRoot -TimeoutSeconds 180
    $exportText = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-windows.log') -Result $export
    if ($export.ExitCode -ne 0) { throw "Windows export exited with code $($export.ExitCode). See artifacts/export-windows.log." }
    Assert-NoEngineErrors -Text $exportText -Context 'Windows export'
    foreach ($expected in @($executable, (Join-Path $exportRoot 'VerticalDistrict.pck'))) {
        if (-not (Test-Path -LiteralPath $expected -PathType Leaf)) { throw "Export did not produce $expected." }
    }
    $assemblies = @(Get-ChildItem -LiteralPath $exportRoot -Filter 'VerticalDistrict.Game.dll' -Recurse -File)
    if ($assemblies.Count -ne 1) { throw 'Export did not produce exactly one game assembly in its runtime directory.' }

    $guideRoot = Join-Path $exportRoot 'Guide'
    [void] [System.IO.Directory]::CreateDirectory($guideRoot)
    foreach ($guide in @('WORLDWIDE_ROOMS.md', 'local-rooms-collections.png', 'local-rooms-cloud-cake.png', 'local-rooms-worldwide.png', 'lobby-only-tokyo.png',
            'COUNTRY_ROOMS.md', 'local-tokyo.png', 'furnished-osaka.png', 'local-rooms-tokyo.png', 'local-rooms-cross-city.png', 'INTERFACE.md', 'interface-controls.png', 'interface-small.png', 'PROGRESSION.md', 'prestige-objective.png', 'prestige-hotel.png', 'FEATURES.md', 'SAVES.md', 'save-browser.png', 'ROOM_SPRITES.md', 'sprite-tower.png', 'standard-offices.png', 'broadcast-offices.png', 'broadcast-tower.png', 'office-variants.png', 'office-interiors.png', 'all-rooms-game.png', 'passage-game.png', 'COMPANY_NAMES.md', 'company-names.png', 'company-inspector.png', 'PRICING.md', 'pricing-hotel.png', 'pricing-residential.png', 'pricing-condo.png', 'OFFICES.md', 'renewal-offers.png', 'manage-renewal.png', 'offices-gallery.png', 'offices-menu.png', 'offices-tenants.png', 'offices-report.png', 'SUBWAY.md', 'subway-game.png', 'subway-full.png', 'subway-gallery.png', 'subway-tokyo.png', 'SERVICES.md', 'SERVICES_REGISTRY.md', 'services-gallery.png', 'services-menu.png', 'services-crews.png', 'services-operations.png', 'services-report.png', 'LEISURE.md', 'LEISURE_REGISTRY.md', 'cinema.png', 'cinema-closed.png', 'cinema-construction.png', 'leisure-cinema-construction.png', 'cinema-films.png', 'leisure-cinema-audience.png', 'leisure-cinema-closed.png', 'leisure-cinema.png', 'leisure-cinema-preview.png', 'leisure-gallery.png', 'leisure-venues.png', 'leisure-tickets.png', 'leisure-preview.png', 'DECOR.md', 'decor-gallery.png', 'decor-small-gallery.png', 'decor-small-page-1.png', 'decor-small-page-2.png', 'decor-small-double.png', 'decor-small-preview.png', 'decor-small-construction.png', 'decor-pieces.png', 'decor-rooms.png', 'DINING.md', 'DINING_CATALOGUE.md', 'dining-home.png', 'dining-all.png', 'dining-menu-compact.png',
        'dining-cafes.png', 'dining-closeup.png', 'dining-compact.png', 'dining-gallery.png', 'dining-orders.png', 'dining-report.png', 'dining-restaurants.png', 'dining-street.png',
        'HOTEL.md', 'HOTEL_CATALOGUE.md', 'HOTEL_SERVICES.md', 'hotel-gallery.png', 'hotel-night.png', 'hotel-calendar.png', 'hotel-suites.png', 'hotel-facilities.png', 'hotel-performance.png', 'hotel-home.png', 'hotel-catalogue.png', 'hotel-preview.png', 'hotel-compact.png', 'RESIDENTIAL.md', 'residential-gallery.png', 'residential-home.png', 'residential-catalogue.png', 'residential-preview.png', 'residential-compact.png', 'SHOPS.md', 'sporting-goods-stores.png', 'sporting-goods-shutters.png', 'fashion-shoppers.gif', 'clothing-stores.png', 'clothing-shutters.png', 'shoes-stores.png', 'shoes-shutters.png', 'kids-stores.png', 'kids-shutters.png', 'bags-stores.png', 'bags-shutters.png',
        'computer-stores.png', 'computer-shutters.png', 'shops-computers.png', 'shops-computers-rush.png', 'shops-computers-checkout.png', 'computer-shoppers.gif', 'shops-motion.gif', 'shops-sports.png', 'shops-sports-checkout.png', 'shops-sports-rush.png', 'video-game-stores.png', 'video-game-shutters.png', 'shops-games.png', 'shops-games-checkout.png', 'shops-games-rush.png', 'electronics-stores.png', 'electronics-shutters.png', 'shops-electronics-moving.png', 'shops-electronics-closed.png', 'shops-electronics.png', 'shops-electronics-rush.png', 'shops-electronics-checkout.png', 'convenience-stores.png', 'convenience-shutters.png', 'shops-convenience.png', 'shops-convenience-rush.png', 'shops-gallery.png', 'shops-books.png', 'shops-orders.png', 'shops-finances.png', 'shops-report.png', 'BACKGROUNDS.md', 'scenery-game.png', 'scenery-gallery.png', 'scenery-towers.png', 'scenery-seoul.png', 'scenery-shanghai.png', 'scenery-new-york.png', 'scenery-midtown.png', 'scenery-bay.png', 'scenery-golden-gate.png', 'scenery-hong-kong.png', 'scenery-hong-kong-scale.png', 'scenery-las-vegas.png', 'scenery-las-vegas-game.png', 'scenery-las-vegas-north.png', 'scenery-las-vegas-overview.png', 'scenery-sphere.png', 'scenery-resorts-world.png', 'scenery-hard-rock.png', 'scenery-vegas-sign.png', 'scenery-vegas-sign-day.png', 'scenery-las-vegas-scale.png', 'scenery-las-vegas-resorts.png', 'scenery-fontainebleau.png', 'MANAGE.md', 'manage-rooms.png', 'manage-shop.png', 'manage-job.png', 'manage-compact.png', 'ANALYTICS.md', 'analytics-overview.png', 'analytics-alerts.png', 'INHABITED_TOWER.md', 'inhabited-morning.png', 'inhabited-lunch.png', 'inhabited-activity.png', 'management-shopper.png',
        'WIDE_SITES.md', 'wide-lobby.png', 'wide-floor.png', 'wide-shop-preview.png', 'wide-district.png', 'wide-overview.png',
        'TOWER_ACTIVITY.md', 'tower-activity.png', 'tower-activity-rooms.png',
        'ELEVATOR_MANAGEMENT.md', 'lift-management.png', 'lift-management-schedule.png', 'lift-management-stops.png', 'lift-management-copy.png',
        'lift-management-shaft.png', 'lift-management-shaft-template.png', 'lift-management-shaft-sparse.png',
        'lift-management-multi.png', 'lift-management-multi-template.png', 'lift-management-multi-conflict.png', 'lift-management-add.png', 'lift-management-bands.png',
        'high-lift-eight-cars.png', 'high-lift-eight-shaft.png',
        'HIGH_CAPACITY_ELEVATORS.md', 'high-lift-transport.png', 'high-lift-picker.png', 'high-lift-bank.png',
        'DEMOLITION.md', 'transit-hover.png', 'transit-confirm.png', 'transit-maintenance.png', 'demolition-target.png', 'demolition-confirm.png', 'demolition-blocked.png', 'SETTINGS.md', 'pause-menu.png', 'settings-display.png', 'settings-audio.png', 'settings-confirm.png', 'title-screen.png', 'GDD_COVERAGE.md', 'Vertical_District_GDD_v0.8.md', 'district-overview.png', 'floor-extend.png', 'floor-unsupported.png', 'FLOOR_CONSTRUCTION.md',
        'UTILITIES.md', 'utility-build.png', 'utility-management.png', 'utility-forecast.png', 'utility-analytics.png', 'utility-equipment.png',
        'SKY_TRANSFERS.md', 'sky-traffic.png', 'sky-quote.png', 'sky-transport.png', 'sky-access.png', 'LOBBY_CONSTRUCTION.md', 'escalator-lobby-1.png', 'escalator-lobby-2.png', 'escalator-lobby-3.png', 'escalator-ride.png', 'escalator-preview.png', 'escalator-side.png',
        'stairs-lobby-2.png', 'stairs-lobby-3.png', 'stairs-commute.png', 'lobby-1.png', 'lobby-2.png', 'lobby-3.png', 'lobby-extension.png', 'lobby-conflict.png', 'lobby-preview.png', 'lobby-required.png')) {
        Copy-Item -LiteralPath (Join-Path $repositoryRoot ('docs/' + $guide)) -Destination $guideRoot
    }
    $skylineGallery = Join-Path $artifactsRoot 'VerticalDistrict-Skylines.html'
    if (Test-Path -LiteralPath $skylineGallery -PathType Leaf) {
        Copy-Item -LiteralPath $skylineGallery -Destination $guideRoot
    }
    foreach ($license in @('PixelifySans-OFL.txt', 'Jersey10-OFL.txt')) {
        Copy-Item -LiteralPath (Join-Path $repositoryRoot ('Assets/Type/' + $license)) -Destination $guideRoot
    }

    Write-Host 'Checking the exported title, credits resources and saved session handoff...'
    $titleLog = Join-Path $artifactsRoot 'export-title.log'
    $title = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $titleLog, '--', '--title-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $titleOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-title-process.log') -Result $title
    if ($title.ExitCode -ne 0) { throw "Exported title smoke exited with code $($title.ExitCode). See artifacts/export-title-process.log." }
    Assert-NoEngineErrors -Text $titleOutput -Context 'Exported title smoke'
    if ($titleOutput -notmatch '(?m)^TITLE_SMOKE_PASS:') { throw 'Exported executable did not report TITLE_SMOKE_PASS.' }
    Write-Host 'Checking shared settings in the exported game...'
    $settingsLog = Join-Path $artifactsRoot 'export-settings.log'
    $settings = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $settingsLog, '--', '--settings-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $settingsOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-settings-process.log') -Result $settings
    if ($settings.ExitCode -ne 0) { throw "Exported settings smoke exited with code $($settings.ExitCode). See artifacts/export-settings-process.log." }
    Assert-NoEngineErrors -Text $settingsOutput -Context 'Exported settings smoke'
    if ($settingsOutput -notmatch '(?m)^SETTINGS_SMOKE_PASS:') { throw 'Exported executable did not report SETTINGS_SMOKE_PASS.' }
    Write-Host 'Running the exported executable outside the editor (120-second limit)...'
    $smokeLog = Join-Path $artifactsRoot 'export-smoke.log'
    [System.IO.File]::WriteAllText($smokeLog, '', $utf8)
    $smoke = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $smokeLog, '--', '--construction-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 120
    $smokeOutput = $smoke.StandardOutput + [Environment]::NewLine + $smoke.StandardError
    [System.IO.File]::WriteAllText((Join-Path $artifactsRoot 'export-smoke-process.log'), $smokeOutput, $utf8)
    if ($smoke.ExitCode -ne 0) { throw "Exported smoke exited with code $($smoke.ExitCode). See artifacts/export-smoke-process.log." }
    Assert-NoEngineErrors -Text $smokeOutput -Context 'Exported smoke'
    if ($smokeOutput -notmatch '(?m)^CONSTRUCTION_SMOKE_PASS:') { throw 'Exported executable did not report CONSTRUCTION_SMOKE_PASS.' }
    Write-Host 'Checking the Local and Worldwide menus, eligibility and construction...'
    $localLog = Join-Path $artifactsRoot 'export-local-rooms.log'
    $localRooms = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $localLog, '--', '--construction-smoke', '--local-rooms-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 90
    $localOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-local-rooms-process.log') -Result $localRooms
    Assert-NoEngineErrors -Text $localOutput -Context 'Exported Local and Worldwide rooms'
    if ($localRooms.ExitCode -ne 0 -or $localOutput -notmatch '(?m)^LOCAL_ROOMS_SMOKE_PASS:') { throw 'Local and Worldwide room checks failed.' }
    Write-Host 'Checking transport demolition, protected rooms and elevator maintenance...'
    $transitLog = Join-Path $artifactsRoot 'export-transit.log'
    $transit = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $transitLog, '--', '--construction-smoke', '--transit-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 90
    $transitOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-transit-process.log') -Result $transit
    if ($transit.ExitCode -ne 0 -or $transitOutput -notmatch '(?m)^TRANSIT_SMOKE_PASS:') {
        throw 'Exported transport demolition and service check failed. See artifacts/export-transit-process.log.'
    }
    Assert-NoEngineErrors -Text $transitOutput -Context 'Exported transport demolition and elevator service'
    Write-Host 'Checking large elevator controls, placement and save continuity...'
    $liftLog = Join-Path $artifactsRoot 'export-high-lifts.log'
    $lifts = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $liftLog, '--', '--construction-smoke', '--high-lifts-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 90
    $liftOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-high-lifts-process.log') -Result $lifts
    if ($lifts.ExitCode -ne 0 -or $liftOutput -notmatch '(?m)^HIGH_LIFTS_SMOKE_PASS:') {
        throw 'Exported large elevator check failed. See artifacts/export-high-lifts-process.log.'
    }
    Assert-NoEngineErrors -Text $liftOutput -Context 'Exported large elevators'
    Write-Host 'Checking elevator management, stop plans, shaft selection, refits and keyboard controls...'
    $fleetLog = Join-Path $artifactsRoot 'export-lift-management.log'
    $fleet = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $fleetLog, '--', '--construction-smoke', '--lift-management-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 120
    $fleetOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-lift-management-process.log') -Result $fleet
    if ($fleet.ExitCode -ne 0 -or $fleetOutput -notmatch '(?m)^LIFT_MANAGEMENT_SMOKE_PASS:') {
        throw 'Exported elevator management check failed. See artifacts/export-lift-management-process.log.'
    }
    Assert-NoEngineErrors -Text $fleetOutput -Context 'Exported elevator management'
    Write-Host 'Checking live tower activity, room rosters and the handoff to a parallel shaft...'
    $activityLog = Join-Path $artifactsRoot 'export-activity.log'
    $activityCheck = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $activityLog, '--', '--construction-smoke', '--activity-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 120
    $activityOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-activity-process.log') -Result $activityCheck
    if ($activityCheck.ExitCode -ne 0 -or $activityOutput -notmatch '(?m)^TOWER_ACTIVITY_PASS:') {
        throw 'Exported activity check failed. See artifacts/export-activity-process.log.'
    }
    Assert-NoEngineErrors -Text $activityOutput -Context 'Exported tower activity'
    Write-Host 'Checking interface size, navigation, compact reports, save drafts and construction costs...'
    $interfaceLog = Join-Path $artifactsRoot 'export-interface.log'
    $interfaceCheck = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $interfaceLog, '--', '--construction-smoke', '--interface-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 180
    $interfaceOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-interface-process.log') -Result $interfaceCheck
    if ($interfaceCheck.ExitCode -ne 0 -or $interfaceOutput -notmatch '(?m)^INTERFACE_SMOKE_PASS:' -or $interfaceOutput -notmatch '(?m)^ADAPTIVE_REPORTS_PASS:') {
        throw 'Exported Interface check failed. See artifacts/export-interface-process.log.'
    }
    Assert-NoEngineErrors -Text $interfaceOutput -Context 'Exported interface sizing'
    Write-Host 'Checking career setup, prestige reports and pause restoration...'
    $prestigeLog = Join-Path $artifactsRoot 'export-prestige.log'
    $prestige = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $prestigeLog, '--', '--construction-smoke', '--prestige-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $prestigeOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-prestige-process.log') -Result $prestige
    if ($prestige.ExitCode -ne 0 -or $prestigeOutput -notmatch '(?m)^PRESTIGE_UI_PASS:') {
        throw 'Exported Prestige check failed. See artifacts/export-prestige-process.log.'
    }
    Assert-NoEngineErrors -Text $prestigeOutput -Context 'Exported Prestige'
    Write-Host 'Checking all 32 shop cards, placement, inspection, daily extension and saved retail orders...'
    $shopsLog = Join-Path $artifactsRoot 'export-shops.log'
    $shops = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $shopsLog, '--', '--construction-smoke', '--shops-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $shopsOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-shops-process.log') -Result $shops
    if ($shops.ExitCode -ne 0 -or $shopsOutput -notmatch '(?m)^ELECTRONICS_STORE_PASS:' -or $shopsOutput -notmatch '(?m)^CONVENIENCE_STORE_PASS:' -or $shopsOutput -notmatch '(?m)^SHOP_COLLECTION_PASS 32 ' -or $shopsOutput -notmatch '(?m)^SHOPS_SMOKE_PASS:') {
        throw 'Exported Shops check failed. See artifacts/export-shops-process.log.'
    }
    Assert-NoEngineErrors -Text $shopsOutput -Context 'Exported shop checks'
    Write-Host 'Checking residential cards, category changes, inspection, placement and demolition...'
    $housingLog = Join-Path $artifactsRoot 'export-residential.log'
    $housing = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $housingLog, '--', '--construction-smoke', '--residential-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $housingOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-residential-process.log') -Result $housing
    if ($housing.ExitCode -ne 0 -or $housingOutput -notmatch '(?m)^RESIDENTIAL_SMOKE_PASS:') {
        throw 'Exported Residential check failed. See artifacts/export-residential-process.log.'
    }
    Assert-NoEngineErrors -Text $housingOutput -Context 'Exported Residential checks'
    Write-Host 'Checking hotel cards, placement, bookings, payments and housekeeping...'
    $hotelLog = Join-Path $artifactsRoot 'export-hotel.log'
    $hotel = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $hotelLog, '--', '--construction-smoke', '--hotel-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $hotelOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-hotel-process.log') -Result $hotel
    if ($hotel.ExitCode -ne 0 -or $hotelOutput -notmatch '(?m)^HOTEL_SMOKE_PASS:' -or
        $hotelOutput -notmatch '(?m)^ROOM_PRICING_PASS:' -or
        $hotelOutput -notmatch '(?m)^HOTEL_EXPANSION_PASS:') {
        throw 'Exported Hotel check failed. See artifacts/export-hotel-process.log.'
    }
    Assert-NoEngineErrors -Text $hotelOutput -Context 'Exported Hotel checks'
    Write-Host 'Checking dining cards, orders, placement, menus and reporting...'
    $diningLog = Join-Path $artifactsRoot 'export-dining.log'
    $dining = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $diningLog, '--', '--construction-smoke', '--dining-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $diningOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-dining-process.log') -Result $dining
    if ($dining.ExitCode -ne 0 -or $diningOutput -notmatch '(?m)^DINING_SMOKE_PASS:') {
        throw 'Exported Dining check failed. See artifacts/export-dining-process.log.'
    }
    Assert-NoEngineErrors -Text $diningOutput -Context 'Exported Dining checks'
    Write-Host 'Checking decor cards, multi-level placement, furniture and undo...'
    $decorLog = Join-Path $artifactsRoot 'export-decor.log'
    $decor = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $decorLog, '--', '--construction-smoke', '--decor-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $decorOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-decor-process.log') -Result $decor
    if ($decor.ExitCode -ne 0 -or $decorOutput -notmatch '(?m)^DECOR_SMOKE_PASS:' -or $decorOutput -notmatch '(?m)^SMALL_DECOR_PASS:') {
        throw 'Exported Decor check failed. See artifacts/export-decor-process.log.'
    }
    Assert-NoEngineErrors -Text $decorOutput -Context 'Exported Decor checks'
    Write-Host 'Checking all exported room sprite sheets, live states and previews...'
    $roomsLog = Join-Path $artifactsRoot 'export-rooms.log'
    $rooms = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $roomsLog, '--', '--construction-smoke', '--rooms-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $roomsOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-rooms-process.log') -Result $rooms
    if ($rooms.ExitCode -ne 0 -or $roomsOutput -notmatch '(?m)^ROOMS_SMOKE_PASS:' -or
        $roomsOutput -notmatch '(?m)^LOCAL_ART_PASS: 450 interiors' -or
        $roomsOutput -notmatch '(?m)^ROOM_MOTION_PASS: 736 designs, 233 vacancy rows' -or
        $roomsOutput -notmatch '(?m)^LIVE_ROOM_ART_PASS ' -or
        $roomsOutput -notmatch '(?m)^HOTEL_SPRITES_PASS:' -or
        $roomsOutput -notmatch '(?m)^STANDARD_OFFICE_SPRITES_PASS:' -or
        $roomsOutput -notmatch '(?m)^BROADCAST_OFFICE_SPRITES_PASS:' -or
        $roomsOutput -notmatch '(?m)^OFFICE_VARIANTS_PASS:') {
        throw 'Exported room sprite check failed. See artifacts/export-rooms-process.log.'
    }
    Assert-NoEngineErrors -Text $roomsOutput -Context 'Exported room sprite checks'
    Write-Host 'Checking transport through single-floor and multi-storey rooms...'
    $passageLog = Join-Path $artifactsRoot 'export-passage.log'
    $passage = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $passageLog, '--', '--construction-smoke', '--passage-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $passageOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-passage-process.log') -Result $passage
    if ($passage.ExitCode -ne 0 -or $passageOutput -notmatch '(?m)^PASSAGE_SMOKE_PASS:' -or $passageOutput -notmatch '(?m)^STAIRS_SMOKE_PASS:' -or $passageOutput -notmatch '(?m)^ESCALATORS_SMOKE_PASS:') {
        throw 'Exported multi-floor transport check failed. See artifacts/export-passage-process.log.'
    }
    Assert-NoEngineErrors -Text $passageOutput -Context 'Exported multi-floor transport checks'
    Write-Host 'Checking Sky Lobby and Skybridge tools, traffic, closure and undo...'
    $skyLog = Join-Path $artifactsRoot 'export-sky.log'
    $sky = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $skyLog, '--', '--construction-smoke', '--sky-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 90
    $skyOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-sky-process.log') -Result $sky
    if ($sky.ExitCode -ne 0 -or $skyOutput -notmatch '(?m)^SKY_SMOKE_PASS:' -or $skyOutput -notmatch '(?m)^SKY_TRANSPORT_PASS:' -or
        $skyOutput -notmatch '(?m)^SKY_CONNECTION_PASS:') {
        throw 'Exported Sky Lobby and Skybridge check failed. See artifacts/export-sky-process.log.'
    }
    Assert-NoEngineErrors -Text $skyOutput -Context 'Exported Sky Lobby and Skybridge checks'
    Write-Host 'Checking Utilities construction, forecasts, outage controls and service map...'
    $utilityLog = Join-Path $artifactsRoot 'export-utility.log'
    $utility = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $utilityLog, '--', '--construction-smoke', '--utility-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 120
    $utilityOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-utility-process.log') -Result $utility
    if ($utility.ExitCode -ne 0 -or $utilityOutput -notmatch '(?m)^UTILITY_SMOKE_PASS:') {
        throw 'Exported Utilities check failed. See artifacts/export-utility-process.log.'
    }
    Assert-NoEngineErrors -Text $utilityOutput -Context 'Exported Utilities checks'
    Write-Host 'Checking company names, locations, stale edits and picker...'
    $companyLog = Join-Path $artifactsRoot 'export-company.log'
    $company = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $companyLog, '--', '--construction-smoke', '--company-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $companyOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-company-process.log') -Result $company
    if ($company.ExitCode -ne 0 -or $companyOutput -notmatch '(?m)^COMPANY_SMOKE_PASS:') {
        throw 'Exported Company check failed. See artifacts/export-company-process.log.'
    }
    Assert-NoEngineErrors -Text $companyOutput -Context 'Exported Company checks'
    Write-Host 'Checking office leases, cutaways, reports and undo...'
    $officesLog = Join-Path $artifactsRoot 'export-offices.log'
    $offices = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $officesLog, '--', '--construction-smoke', '--offices-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $officesOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-offices-process.log') -Result $offices
    if ($offices.ExitCode -ne 0 -or $officesOutput -notmatch '(?m)^OFFICES_SMOKE_PASS:' -or
        $officesOutput -notmatch '(?m)^OFFICE_RENEWALS_PASS:') {
        throw 'Exported Offices check failed. See artifacts/export-offices-process.log.'
    }
    Assert-NoEngineErrors -Text $officesOutput -Context 'Exported Offices checks'
    Write-Host 'Checking subway placement, location art, and undo...'
    $subwayLog = Join-Path $artifactsRoot 'export-subway.log'
    $subway = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $subwayLog, '--', '--construction-smoke', '--subway-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $subwayOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-subway-process.log') -Result $subway
    if ($subway.ExitCode -ne 0 -or $subwayOutput -notmatch '(?m)^SUBWAY_SMOKE_PASS:' -or $subwayOutput -notmatch '(?m)^SUBWAY_ANIMATION_PASS:' -or $subwayOutput -notmatch '(?m)^SUBWAY_DEMAND_PASS:') {
        throw 'Exported Subway check failed. See artifacts/export-subway-process.log.'
    }
    Assert-NoEngineErrors -Text $subwayOutput -Context 'Exported Subway checks'
    Write-Host 'Checking services cards, multi-level placement, dispatch and undo...'
    $servicesLog = Join-Path $artifactsRoot 'export-services.log'
    $services = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $servicesLog, '--', '--construction-smoke', '--services-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $servicesOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-services-process.log') -Result $services
    if ($services.ExitCode -ne 0 -or $servicesOutput -notmatch '(?m)^SERVICES_SMOKE_PASS:' -or
        $servicesOutput -notmatch '(?m)^OPERATIONS_MENU_PASS:') {
        throw 'Exported Services check failed. See artifacts/export-services-process.log.'
    }
    Assert-NoEngineErrors -Text $servicesOutput -Context 'Exported Services checks'
    Write-Host 'Checking leisure cards, multi-level placement, tickets and undo...'
    $leisureLog = Join-Path $artifactsRoot 'export-leisure.log'
    $leisure = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $leisureLog, '--', '--construction-smoke', '--leisure-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $leisureOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-leisure-process.log') -Result $leisure
    if ($leisure.ExitCode -ne 0 -or $leisureOutput -notmatch '(?m)^LEISURE_SMOKE_PASS:' -or
        $leisureOutput -notmatch '(?m)^CINEMA_PASS:' -or
        $leisureOutput -notmatch '(?m)^CINEMA_PROGRAMME_PASS:' -or
        $leisureOutput -notmatch '(?m)^CINEMA_CONSTRUCTION_PASS:') {
        throw 'Exported Leisure check failed. See artifacts/export-leisure-process.log.'
    }
    Assert-NoEngineErrors -Text $leisureOutput -Context 'Exported Leisure checks'
    Write-Host 'Checking the exported Analytics dashboard and tower navigation...'
    $analyticsLog = Join-Path $artifactsRoot 'export-analytics.log'
    $analytics = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $analyticsLog, '--', '--construction-smoke', '--analytics-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $analyticsOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-analytics-process.log') -Result $analytics
    if ($analytics.ExitCode -ne 0) { throw "Exported Analytics check failed. See artifacts/export-analytics-process.log." }
    Assert-NoEngineErrors -Text $analyticsOutput -Context 'Exported Analytics smoke'
    if ($analyticsOutput -notmatch '(?m)^ANALYTICS_SMOKE_PASS:') { throw 'Missing exported Analytics success marker.' }
    Write-Host 'Checking the exported Manage menu and tower navigation...'
    $manageLog = Join-Path $artifactsRoot 'export-manage.log'
    $manage = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $manageLog, '--', '--construction-smoke', '--manage-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $manageOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-manage-process.log') -Result $manage
    if ($manage.ExitCode -ne 0) { throw "Exported Manage check failed. See artifacts/export-manage-process.log." }
    Assert-NoEngineErrors -Text $manageOutput -Context 'Exported Manage smoke'
    if ($manageOutput -notmatch '(?m)^MANAGE_SMOKE_PASS:') { throw 'Missing exported Manage success marker.' }
    Write-Host 'Checking the exported location profiles and camera...'
    $sceneryLog = Join-Path $artifactsRoot 'export-scenery.log'
    $scenery = Invoke-ExportEngineProcess -Executable $executable -Arguments @('--headless', '--log-file', $sceneryLog, '--', '--construction-smoke', '--scenery-smoke') -WorkingDirectory $exportRoot -TimeoutSeconds 60
    $sceneryOutput = Write-ProcessLog -Path (Join-Path $artifactsRoot 'export-scenery-process.log') -Result $scenery
    if ($scenery.ExitCode -ne 0) { throw "Exported Scenery check failed. See artifacts/export-scenery-process.log." }
    Assert-NoEngineErrors -Text $sceneryOutput -Context 'Exported Scenery smoke'
    if ($sceneryOutput -notmatch '(?m)^SCENERY_SMOKE_PASS:') { throw 'Missing exported Scenery success marker.' }
    $smokeEvidenceRoot = Join-Path $exportRoot 'artifacts'
    $retainedEvidenceRoot = Join-Path $artifactsRoot ('export-smoke-evidence-' + [Guid]::NewGuid().ToString('N'))
    # Only publish the freshly smoke-tested directory. Preserve any prior export
    # and explicitly verify both directory move targets stay inside artifacts.
    $artifactPrefix = [System.IO.Path]::GetFullPath($artifactsRoot).TrimEnd([char]92) + [char]92
    $previousExportRoot = Join-Path $artifactsRoot ('windows.previous-' + [Guid]::NewGuid().ToString('N'))
    foreach ($checkedPath in @($exportRoot, $publishedExportRoot, $previousExportRoot, $smokeEvidenceRoot, $retainedEvidenceRoot)) {
        if (-not [System.IO.Path]::GetFullPath($checkedPath).StartsWith($artifactPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing export directory move outside artifacts: $checkedPath"
        }
    }
    if (Test-Path -LiteralPath $smokeEvidenceRoot -PathType Container) {
        Move-Item -LiteralPath $smokeEvidenceRoot -Destination $retainedEvidenceRoot
    }
    if (Test-Path -LiteralPath $publishedExportRoot) {
        Move-Item -LiteralPath $publishedExportRoot -Destination $previousExportRoot
    }
    try { Move-Item -LiteralPath $exportRoot -Destination $publishedExportRoot }
    catch {
        if ((Test-Path -LiteralPath $previousExportRoot) -and -not (Test-Path -LiteralPath $publishedExportRoot)) {
            Move-Item -LiteralPath $previousExportRoot -Destination $publishedExportRoot
        }
        throw
    }
    Write-Host "Windows export and exported smoke passed: $(Join-Path $publishedExportRoot 'VerticalDistrict.exe')"
    Write-Host 'Distribute the entire artifacts/windows folder, including its .pck and .NET runtime data directory.'
}
finally { Pop-Location }
