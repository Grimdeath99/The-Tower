[CmdletBinding()]
param([string] $GodotPath, [switch] $Headless)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$toolchain = . (Join-Path $PSScriptRoot 'setup.ps1') -GodotPath $GodotPath
$logPath = Join-Path $toolchain.RepositoryRoot 'artifacts/placement-scene.log'
$started = [DateTime]::UtcNow
$engineArguments = @('--path', $toolchain.RepositoryRoot, '--log-file', $logPath, 'res://Scenes/TransportPlacement.tscn')
if ($Headless) { $engineArguments += '--headless' }
$engineArguments += @('--', '--construction-smoke', '--placement-smoke')
if (!$Headless) { $engineArguments += '--management-captures' }
$run = Invoke-VerticalDistrictProcess -Executable $toolchain.GodotPath -WorkingDirectory $toolchain.RepositoryRoot -TimeoutSeconds 90 -Arguments $engineArguments
$output = $run.StandardOutput + [Environment]::NewLine + $run.StandardError
Write-Host $output.Trim()
$errors = @($output -split '\r?\n' | Where-Object {
    $_ -match '(?i)^\s*(SCRIPT ERROR:|ERROR:)|CONSTRUCTION_SMOKE_FAIL|Unhandled exception' -and
    $_ -notmatch '^\s*ERROR: Failed to read the root certificate store\.\s*$'
})
if ($run.ExitCode -ne 0 -or $errors.Count -gt 0 -or $output -notmatch '(?m)^TRANSPORT_PLACEMENT_SMOKE_PASS:' -or
    $output -notmatch '(?m)^TRANSPORT_WINGS_PASS:' -or $output -notmatch '(?m)^TRANSPORT_ENTRANCE_PASS:') {
    throw "Transport placement acceptance failed. See $logPath"
}
if (!$Headless) {
    foreach ($name in @('stairs-preview', 'stairs-built', 'stacked', 'escalators', 'rejected', 'elevator-preview', 'elevators-built', 'extension-preview', 'extension-built', 'disconnected', 'split-roof', 'behind-shaft', 'clearance', 'unaffordable')) {
        $capture = Join-Path $toolchain.RepositoryRoot "artifacts/placement-$name.png"
        if (!(Test-Path -LiteralPath $capture) -or (Get-Item -LiteralPath $capture).LastWriteTimeUtc -lt $started) {
            throw "Missing fresh placement capture: $capture"
        }
        Write-Host "Rendered: $capture"
    }
}
Write-Host 'Transport placement acceptance passed.'
