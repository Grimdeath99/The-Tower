[CmdletBinding()]
param(
    [string] $GodotPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Dot-source setup so the same hidden, redirected process launcher handles both
# engine validation and the integration test. Setup emits one toolchain object.
$toolchain = . (Join-Path $PSScriptRoot 'setup.ps1') -GodotPath $GodotPath
Push-Location -LiteralPath $toolchain.RepositoryRoot
try {
    Write-Host 'Building the integrated solution...'
    & $toolchain.DotnetPath build VerticalDistrict.sln --nologo
    if ($LASTEXITCODE -ne 0) { throw "Solution build failed with exit code $LASTEXITCODE." }

    foreach ($suite in @('Core', 'Transport', 'Persistence', 'Geography', 'Simulation', 'Finance', 'Management', 'Progression')) {
        $testProject = "tests/VerticalDistrict.$suite.Tests"
        Write-Host "Running $suite tests..."
        & $toolchain.DotnetPath run --project $testProject -c Release
        if ($LASTEXITCODE -ne 0) { throw "$suite tests failed with exit code $LASTEXITCODE." }
    }

    function Invoke-VerticalDistrictSceneCheck {
        param([string] $Scenario, [string] $LogName, [switch] $SingleCore)
        $logPath = Join-Path $toolchain.RepositoryRoot "artifacts/$LogName"
        [System.IO.File]::WriteAllText($logPath, '', (New-Object System.Text.UTF8Encoding($false)))
        $timeout = if ($Scenario -in @('construction','interface','local-rooms')) { 180 } else { 60 }
        Write-Host "Running the Godot $Scenario scene smoke test ($timeout-second limit)..."
        $flags = @("--$Scenario-smoke")
        if ($Scenario -in @('thread','cpu')) { $flags += '--title-smoke' }
        if ($SingleCore) { $flags += '--single-core' }
        if ($Scenario -in @('local-rooms','interface','transit','high-lifts','lift-management','prestige','analytics','manage','scenery','rooms','shops','residential','hotel','dining','decor','leisure','services','utility','subway','offices','company','passage','sky')) { $flags += '--construction-smoke' }
        $arguments = @(
            '--headless', '--path', $toolchain.RepositoryRoot, '--log-file', $logPath, '--'
        ) + $flags
        $smoke = Invoke-VerticalDistrictProcess -Executable $toolchain.GodotPath -WorkingDirectory $toolchain.RepositoryRoot -TimeoutSeconds $timeout -Arguments $arguments
        $processOutput = $smoke.StandardOutput + [Environment]::NewLine + $smoke.StandardError
        Write-Host $processOutput.Trim()
        $logOutput = Get-Content -LiteralPath $logPath -Raw
        $allOutput = $processOutput + [Environment]::NewLine + $logOutput
        if ($allOutput -match 'Failed to read the root certificate store\.') {
            Write-Warning 'Godot could not read the Windows root certificate store. These offline tests do not use network certificates.'
        }
        $errors = @($allOutput -split '\r?\n' | Where-Object {
            $_ -match '(?i)^\s*(SCRIPT ERROR:|ERROR:)|(CONSTRUCTION|TITLE|SETTINGS)_SMOKE_FAIL|Unhandled exception' -and
            $_ -notmatch '^\s*ERROR: Failed to read the root certificate store\.\s*$'
        } | Select-Object -Unique)
        if ($smoke.ExitCode -ne 0) { throw "Godot exited with code $($smoke.ExitCode). Log: $logPath" }
        if ($errors.Count -gt 0) { throw "Godot reported errors: $($errors -join [Environment]::NewLine). Log: $logPath" }
        # Require a fresh marker in this process, even if a stale log was present.
        if ($Scenario -eq 'services' -and $processOutput -cnotmatch '(?m)^OPERATIONS_MENU_PASS:') { throw "Crew menu checks failed. Log: $logPath" }
        if ($Scenario -eq 'sky' -and $processOutput -cnotmatch '(?m)^SKY_TRANSPORT_PASS:') { throw "Sky Lobby transport checks failed. Log: $logPath" }
        if ($Scenario -eq 'passage' -and $processOutput -cnotmatch '(?m)^ESCALATORS_SMOKE_PASS:') { throw "Escalator checks failed. Log: $logPath" }
        if ($Scenario -eq 'passage' -and $processOutput -cnotmatch '(?m)^STAIRS_SMOKE_PASS:') { throw "Staircase checks failed. Log: $logPath" }
        if ($Scenario -eq 'subway' -and $processOutput -cnotmatch '(?m)^SUBWAY_ANIMATION_PASS:') { throw "Subway animation checks failed. Log: $logPath" }
        if ($Scenario -eq 'subway' -and $processOutput -cnotmatch '(?m)^SUBWAY_DEMAND_PASS:') { throw "Subway demand checks failed. Log: $logPath" }
        if ($Scenario -eq 'decor' -and $processOutput -cnotmatch '(?m)^SMALL_DECOR_PASS:') { throw "Small Decor checks failed. Log: $logPath" }
        if ($Scenario -eq 'leisure' -and ($processOutput -cnotmatch '(?m)^CINEMA_PASS:' -or $processOutput -cnotmatch '(?m)^CINEMA_PROGRAMME_PASS:' -or $processOutput -cnotmatch '(?m)^CINEMA_CONSTRUCTION_PASS:')) { throw "Cinema checks failed. Log: $logPath" }
        if ($Scenario -eq 'hotel' -and $processOutput -cnotmatch '(?m)^ROOM_PRICING_PASS:') { throw "Room pricing controls did not pass. Log: $logPath" }
        if ($Scenario -eq 'hotel' -and $processOutput -cnotmatch '(?m)^HOTEL_EXPANSION_PASS:') { throw "Hotel calendar did not pass. Log: $logPath" }
        if ($Scenario -eq 'rooms' -and $processOutput -cnotmatch '(?m)^ROOM_MOTION_PASS:') { throw "Room animation checks did not pass. Log: $logPath" }
        if ($Scenario -eq 'rooms' -and $processOutput -cnotmatch '(?m)^HOTEL_SPRITES_PASS:') { throw "Hotel sprite checks did not pass. Log: $logPath" }
        $marker = if ($Scenario -eq 'prestige') { 'PRESTIGE_UI_PASS:' } else { $Scenario.ToUpperInvariant().Replace('-', '_') + '_SMOKE_PASS:' }
        if ($processOutput -cnotmatch "(?m)^$marker") { throw "Missing $marker in process output. Log: $logPath" }
    }
    Invoke-VerticalDistrictSceneCheck -Scenario 'construction' -LogName 'headless-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'local-rooms' -LogName 'local-rooms-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'transit' -LogName 'transit-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'lift-management' -LogName 'lift-management-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'high-lifts' -LogName 'high-lifts-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'interface' -LogName 'interface-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'prestige' -LogName 'prestige-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'title' -LogName 'title-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'cpu' -LogName 'cpu-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'thread' -LogName 'thread-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'thread' -LogName 'single-core-smoke.log' -SingleCore
    Invoke-VerticalDistrictSceneCheck -Scenario 'settings' -LogName 'settings-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'analytics' -LogName 'analytics-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'manage' -LogName 'manage-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'scenery' -LogName 'scenery-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'rooms' -LogName 'rooms-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'shops' -LogName 'shops-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'residential' -LogName 'residential-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'dining' -LogName 'dining-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'sky' -LogName 'sky-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'passage' -LogName 'passage-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'company' -LogName 'company-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'offices' -LogName 'offices-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'subway' -LogName 'subway-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'services' -LogName 'services-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'utility' -LogName 'utility-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'leisure' -LogName 'leisure-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'decor' -LogName 'decor-smoke.log'
    Invoke-VerticalDistrictSceneCheck -Scenario 'hotel' -LogName 'hotel-smoke.log'
    Write-Host 'Verification passed. Solution build, seven test suites, construction, title, settings, Analytics, Manage, scenery, room, shop, residential, dining, leisure, services, utilities, subway, offices, company names, multi-floor transport, decor and hotel scenes.'
}
finally {
    Pop-Location
}
