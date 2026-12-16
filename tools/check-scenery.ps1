[CmdletBinding()]
param([string] $GodotPath, [switch] $Headless, [switch] $Performance, [switch] $Pilot, [switch] $ImportAssets, [switch] $SphereReel, [switch] $ResortsReel, [switch] $HardRockReel, [switch] $VegasSignReel)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($VegasSignReel -and ($Headless -or $Performance -or $Pilot)) {
    throw 'The Las Vegas sign reel needs a full desktop scenery capture.'
}
$t = . (Join-Path $PSScriptRoot 'setup.ps1') -GodotPath $GodotPath
Push-Location -LiteralPath $t.RepositoryRoot
try {
    if ($ImportAssets) {
        $import = Invoke-VerticalDistrictProcess -Executable $t.GodotPath -WorkingDirectory $t.RepositoryRoot -Arguments @('--headless','--path',$t.RepositoryRoot,'--import') -TimeoutSeconds 160
        if ($import.ExitCode -ne 0) { throw $import.StandardError }
    }
    & $t.DotnetPath build VerticalDistrict.Game.csproj --nologo
    if ($LASTEXITCODE) { throw 'Scenery build failed.' }
    $name = if ($Performance) { 'performance' } elseif ($Headless) { 'logic' } else { 'render' }
    $flags = @('--windowed','--resolution','1672x940','--audio-driver','Dummy')
    if ($Headless) { $flags = @('--headless') }
    if ($Performance) { $flags = @('--windowed','--resolution','1920x1080','--audio-driver','Dummy') }
    $log = Join-Path $t.RepositoryRoot "artifacts/scenery-$name.log"
    $flags += @('--path',$t.RepositoryRoot,'--log-file',$log,'--','--construction-smoke')
    if ($Performance) { $flags += '--scenery-performance' }
    else {
        $flags += '--scenery-smoke'
        if (!$Headless) { $flags += '--scenery-captures' }
        if ($Pilot) { $flags += '--scenery-pilot' }
        if ($ResortsReel) { $flags += '--resorts-reel' }
        if ($SphereReel) { $flags += '--sphere-reel' }
        if ($HardRockReel) { $flags += '--hard-rock-reel' }
        if ($VegasSignReel) { $flags += '--vegas-sign-reel' }
    }
    $result = Invoke-VerticalDistrictProcess -Executable $t.GodotPath -WorkingDirectory $t.RepositoryRoot -Arguments $flags -TimeoutSeconds 180
    Write-Host $result.StandardOutput
    $errors = ($result.StandardError -split '\r?\n' | Where-Object { $_ -match '(ERROR:|^SHADER ERROR)' -and $_ -notmatch 'Failed to read the root certificate store' })
    if ($result.ExitCode -ne 0 -or $errors -or $result.StandardOutput -notmatch '(?m)^SCENERY_(SMOKE|PERFORMANCE)_PASS:') {
        Write-Host $errors
        throw "Scenery check failed. See $log."
    }
}
finally { Pop-Location }
