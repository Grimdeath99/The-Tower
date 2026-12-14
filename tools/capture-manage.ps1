[CmdletBinding()]
param([string] $GodotPath, [switch] $Headless)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$toolchain = . (Join-Path $PSScriptRoot 'setup.ps1') -GodotPath $GodotPath
Push-Location -LiteralPath $toolchain.RepositoryRoot
try {
    & $toolchain.DotnetPath build VerticalDistrict.Game.csproj --nologo
    if ($LASTEXITCODE) { throw 'Manage build failed.' }
    $argsList = if ($Headless) { @('--headless') } else { @('--resolution','1672x940','--windowed') }
    $argsList = @($argsList) + @('--path', $toolchain.RepositoryRoot, '--log-file',
        (Join-Path $toolchain.RepositoryRoot 'artifacts/manage-render.log'), '--','--construction-smoke','--manage-smoke')
    if (!$Headless) { $argsList += '--management-captures' }
    $result = Invoke-VerticalDistrictProcess -Executable $toolchain.GodotPath -WorkingDirectory $toolchain.RepositoryRoot -Arguments $argsList
    Write-Host $result.StandardOutput
    if ($result.ExitCode -ne 0 -or $result.StandardOutput -notmatch '(?m)^MANAGE_SMOKE_PASS:') {
        Write-Host $result.StandardError
        throw 'Manage check failed. See artifacts/manage-render.log.'
    }
}
finally { Pop-Location }
