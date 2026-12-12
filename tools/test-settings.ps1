[CmdletBinding()]
param([string] $GodotPath)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$toolchain = . (Join-Path $PSScriptRoot 'setup.ps1') -GodotPath $GodotPath
Push-Location -LiteralPath $toolchain.RepositoryRoot
try {
    & $toolchain.DotnetPath build VerticalDistrict.Game.csproj --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Settings test build failed.' }

    # The standalone renderer is required for geometry, swap interval and viewport captures.
    # Both processes use the same per-run profile below artifacts, separate from player files.
    $argument = '--settings-smoke'
    foreach ($phase in @('smoke','restart')) {
        $path = Join-Path $toolchain.RepositoryRoot "artifacts/settings-render-$phase.log"
        $run = Invoke-VerticalDistrictProcess -Executable $toolchain.GodotPath -WorkingDirectory $toolchain.RepositoryRoot -TimeoutSeconds 90 -Arguments @(
            '--path', $toolchain.RepositoryRoot, '--audio-driver', 'Dummy', '--log-file', $path, '--', $argument
        )
        $output = $run.StandardOutput + [Environment]::NewLine + $run.StandardError
        Write-Host $output.Trim()
        $marker = 'SETTINGS_' + $phase.ToUpperInvariant() + '_PASS:'
        if ($run.ExitCode -ne 0 -or $output -notmatch "(?m)^$marker" -or $output -match '(?m)^(SCRIPT ERROR|ERROR):') {
            throw "Godot settings $phase failed. See $path."
        }
        if ($phase -eq 'smoke') {
            if ($output -notmatch '(?m)^SETTINGS_TIMEOUT_PASS:') { throw 'Display trial did not run.' }
            if ($output -notmatch '(?m)^SETTINGS_PROFILE: ([a-f0-9]{32})') { throw 'Settings profile ID missing.' }
            $argument = '--settings-restart=' + $Matches[1]
        }
    }
}
finally { Pop-Location }
