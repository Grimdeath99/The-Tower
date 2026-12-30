[CmdletBinding()]
param()

# Produce an offline, editable PNG collection without generated import metadata.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$assets = Join-Path $root 'Assets/Rooms'
$destination = Join-Path $root 'artifacts/VerticalDistrict-Animated-Room-Sprites.zip'
$staging = Join-Path $root ('.build/sprite-pack-' + [Guid]::NewGuid().ToString('N'))
$pack = Join-Path $staging 'Assets/Rooms'
$guide = Join-Path $staging 'Guide'
$utf8 = [Text.UTF8Encoding]::new($false)
$manifest = [IO.File]::ReadAllText((Join-Path $assets 'frames.json'))
$template = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'room-sprites.html'))
$marker = '/*ROOM_FRAME_INDEX*/{}'
foreach ($tag in @($marker,'/*ROOM_LABELS*/{}','/*CINEMA_FILMS*/[]')) {
    if (!$template.Contains($tag)) { throw "Missing sprite browser marker $tag" }
}
[void][IO.Directory]::CreateDirectory($guide)
[void][IO.Directory]::CreateDirectory($pack)
$sets = $manifest | ConvertFrom-Json
$count = 0
$motions = 0
$loops = 0
$utilities = 0
foreach ($entry in $sets.PSObject.Properties) {
    foreach ($path in $entry.Value.sheets) {
        if ($path -cnotmatch '^[A-Za-z]+/[a-z0-9-]+[.]png$') { throw "Invalid sprite filename $path" }
        $file = Join-Path $pack $path
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
        Copy-Item -LiteralPath (Join-Path $assets $path) -Destination $file
        $count++
        if ($path.StartsWith('Motion/')) {
            $motions++
            $states = @('some','busy','closed','construction')
            $frames = $entry.Value.frames.PSObject.Properties
            if ($frames['motion-vacant-0']) { $states += 'vacant' }
            foreach ($state in $states) {
                for ($i = 0; $i -lt 6; $i++) {
                    $frame = $frames["motion-$state-$i"]
                    if (!$frame -or $entry.Value.sheets[$frame.Value[0]] -cne $path) {
                        throw "Incomplete $state animation on $path"
                    }
                }
                $loops++
            }
        }
    }
    # Utility interiors are indexed by the game separately. Preserve their
    # project paths so the same browser works in the project and after unzip.
    if ($entry.Value.sheets[0].StartsWith('Motion/')) {
        $id = $entry.Name
        if ($id -cnotmatch '^[a-z0-9-]+$') { throw "Invalid utility ID $id" }
        $path = "vd_utilities/sprites/$id.png"
        $file = Join-Path $staging $path
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
        Copy-Item -LiteralPath (Join-Path $root $path) -Destination $file
        $utilities++
        $count++
    }
}
if (!$motions) { throw 'No animated sheets found. Run tools/draw-room-motion.cjs first.' }
$guides = @('ROOM_SPRITES.md','clothing-stores.png','clothing-shutters.png','shoes-stores.png','shoes-shutters.png','kids-stores.png','kids-shutters.png','bags-stores.png','bags-shutters.png',
    'computer-stores.png','computer-shutters.png','sporting-goods-stores.png','sporting-goods-shutters.png','video-game-stores.png','video-game-shutters.png','electronics-stores.png','electronics-shutters.png','convenience-stores.png','convenience-shutters.png','sprite-tower.png','standard-offices.png','broadcast-offices.png',
    'office-variants.png','office-interiors.png','hotel-gallery.png','hotel-night.png','cinema.png','subway-tokyo.png','subway-gallery.png','decor-small-gallery.png','cinema-closed.png','cinema-construction.png','cinema-films.png')
foreach ($name in $guides) {
    Copy-Item -LiteralPath (Join-Path $root ('docs/' + $name)) -Destination $guide
}
[IO.File]::WriteAllText((Join-Path $pack 'frames.json'), $manifest, $utf8)
$films = [IO.File]::ReadAllText((Join-Path $root 'Data/cinema-films.json'))
$template = $template.Replace('/*CINEMA_FILMS*/[]', $films.Replace('</', '<\/'))
# The generated room list supplies display names for standard rooms. Local
# designs also support searching by city, country and role. Keep old projects
# browsable when no generation output is available.
$labels = @{}
$catalogFile = Join-Path $root '.build/room-motion.json'
if (Test-Path -LiteralPath $catalogFile) {
    $rooms = [IO.File]::ReadAllText($catalogFile) | ConvertFrom-Json
    if ($rooms.Count -ne $motions) { throw "Expected $($rooms.Count) animation sheets, found $motions." }
    foreach ($room in $rooms) {
        $entry = $sets.PSObject.Properties[$room.id]
        if (!$entry -or !$entry.Value.frames.PSObject.Properties['motion-some-0']) {
            throw "Missing animation for $($room.id)"
        }
        if ([bool]$entry.Value.frames.PSObject.Properties['motion-vacant-0'] -ne ($room.vacancy -ne 'None')) {
            throw "Incorrect vacancy animation for $($room.id)"
        }
        $labels[$room.id] = @{ name = $room.name }
    }
}
foreach ($room in ([IO.File]::ReadAllText((Join-Path $root 'Data/local-rooms.json')) | ConvertFrom-Json)) {
    $labels[$room.id] = @{ name = $room.name; origin = $room.origin; country = $room.country; role = $room.role }
}
$template = $template.Replace('/*ROOM_LABELS*/{}', ($labels | ConvertTo-Json -Compress).Replace('</', '<\/'))
$html = $template.Replace($marker, $manifest.Replace('</', '<\/'))
[IO.File]::WriteAllText((Join-Path $pack 'index.html'), $html, $utf8)
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
$temp = $staging + '.zip'
# Windows PowerShell can emit backslashes from CreateFromDirectory, which
# breaks links in the unpacked browser on non-Windows systems.
$zip = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in [IO.Directory]::EnumerateFiles($staging, '*', [IO.SearchOption]::AllDirectories)) {
        $name = $file.Substring($staging.Length + 1).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file, $name)
    }
} finally { $zip.Dispose() }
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
Write-Host "Verified $count sheets including $motions animation sheets ($loops loops) and $utilities utility interiors, frame index, browser and guide in $destination"
$local = Join-Path $root 'artifacts/AnimatedRoomSpriteBrowser.html'
[IO.File]::WriteAllText($local, $html.Replace('<head>', '<head><base href="../Assets/Rooms/">'), $utf8)
Write-Host "Offline browser at $local"
