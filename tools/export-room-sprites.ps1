[CmdletBinding()]
param()

# Produce an offline, editable PNG collection without generated import metadata.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$assets = Join-Path $root 'Assets/Rooms'
$destination = Join-Path $root 'artifacts/VerticalDistrict-Room-Sprites.zip'
$staging = Join-Path $root ('.build/sprite-pack-' + [Guid]::NewGuid().ToString('N'))
$pack = Join-Path $staging 'Assets/Rooms'
$guide = Join-Path $staging 'Guide'
$utf8 = [Text.UTF8Encoding]::new($false)
$manifest = [IO.File]::ReadAllText((Join-Path $assets 'frames.json'))
$template = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'room-sprites.html'))
$marker = '/*ROOM_FRAME_INDEX*/{}'
if (!$template.Contains($marker)) { throw 'Missing sprite browser index marker.' }
[void][IO.Directory]::CreateDirectory($guide)
[void][IO.Directory]::CreateDirectory($pack)
$sets = $manifest | ConvertFrom-Json
$count = 0
foreach ($entry in $sets.PSObject.Properties) {
    foreach ($path in $entry.Value.sheets) {
        if ($path -cnotmatch '^[A-Za-z]+/[a-z0-9-]+[.]png$') { throw "Invalid sprite filename $path" }
        $file = Join-Path $pack $path
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
        Copy-Item -LiteralPath (Join-Path $assets $path) -Destination $file
        $count++
    }
}
$guides = @('ROOM_SPRITES.md','electronics-stores.png','electronics-shutters.png','convenience-stores.png','sprite-tower.png','standard-offices.png','broadcast-offices.png',
    'office-variants.png','office-interiors.png','hotel-gallery.png','hotel-night.png','cinema.png','subway-tokyo.png','subway-gallery.png','decor-small-gallery.png','cinema-closed.png','cinema-construction.png','cinema-films.png')
foreach ($name in $guides) {
    Copy-Item -LiteralPath (Join-Path $root ('docs/' + $name)) -Destination $guide
}
[IO.File]::WriteAllText((Join-Path $pack 'frames.json'), $manifest, $utf8)
$films = [IO.File]::ReadAllText((Join-Path $root 'Data/cinema-films.json'))
$template = $template.Replace('/*CINEMA_FILMS*/[]', $films.Replace('</', '<\/'))
$html = $template.Replace($marker, $manifest.Replace('</', '<\/'))
[IO.File]::WriteAllText((Join-Path $pack 'index.html'), $html, $utf8)
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
$temp = $staging + '.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($staging, $temp, [IO.Compression.CompressionLevel]::Optimal, $false)
$archive = [IO.Compression.ZipFile]::OpenRead($temp)
try {
    if ($archive.Entries.Count -ne $count + 2 + $guides.Count) { throw 'Unexpected file count in sprite package.' }
    foreach ($item in $archive.Entries) {
        $stream = $item.Open()
        try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
        finally { $stream.Dispose() }
        if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $staging $item.FullName) -Algorithm SHA256).Hash) {
            throw "Incorrect packed file $($item.FullName)"
        }
    }
} finally { $archive.Dispose() }
Copy-Item -LiteralPath $temp -Destination $destination
Write-Host "Verified $count sheets, frame index, browser and guide in $destination"
$local = Join-Path $root 'artifacts/RoomSpriteBrowser.html'
[IO.File]::WriteAllText($local, $html.Replace('<head>', '<head><base href="../Assets/Rooms/">'), $utf8)
Write-Host "Offline browser at $local"
