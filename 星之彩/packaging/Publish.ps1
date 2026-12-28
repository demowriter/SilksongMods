# Called by Build.ps1. Only explicitly listed files may enter a public ZIP.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$licenseFile=Join-Path (Split-Path -Parent $root) 'LICENSE'

function New-StarColorArchive([string]$Path,[System.Collections.IDictionary]$Files) {
    foreach ($file in $Files.Values) {
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) {throw "Missing release file $file"}
    }
    $parent=Split-Path -Parent $Path
    [void][IO.Directory]::CreateDirectory($parent)
    $temp=Join-Path $parent ([IO.Path]::GetRandomFileName())
    try {
        $zip=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($key in $Files.Keys) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$Files[$key],$key)
            }
        } finally {$zip.Dispose()}
        $zip=[IO.Compression.ZipFile]::OpenRead($temp)
        try {
            if ($zip.Entries.Count -ne $Files.Count) {throw 'Unexpected ZIP entries'}
            foreach ($key in $Files.Keys) {
                $stream=$zip.GetEntry($key).Open()
                try {
                    if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $Files[$key]).Hash) {
                        throw "ZIP content mismatch for $key"
                    }
                } finally {$stream.Dispose()}
            }
        } finally {$zip.Dispose()}
        [IO.File]::Move($temp,$Path)
    } finally {
        if (Test-Path -LiteralPath $temp) {Remove-Item -LiteralPath $temp}
    }
    $hash=(Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$Path.sha256","$hash  $([IO.Path]::GetFileName($Path))"+[Environment]::NewLine,[Text.Encoding]::ASCII)
    Write-Output "Package $Path"
    Write-Output "SHA256  $hash"
}

function Get-ManualFiles {
    return [ordered]@{
        'BepInEx/plugins/StarColor/StarColor.dll'=$dll
        'BepInEx/plugins/StarColor/README.md'=$manual
        'BepInEx/plugins/StarColor/LICENSE'=$licenseFile
    }
}

function New-NexusRelease {
    $folder=Join-Path $dest 'Nexus'
    $page=Join-Path $folder 'Page'
    [void][IO.Directory]::CreateDirectory($page)
    Copy-Item -LiteralPath "$root\nexus\Description.txt","$root\nexus\Listing.txt" -Destination $page -Force
    $pictures=@('cover','presets','palette','moves','abyss','profiles','options','ingame')
    for ($i=0; $i -lt $pictures.Length; $i++) {
        $name=$pictures[$i]
        $label=if ($name -eq 'moves') {'attacks'} else {$name}
        $file='{0:00}-{1}.png' -f ($i+1),$label
        Copy-Item -LiteralPath "$root\docs\$name.png" -Destination "$page\$file" -Force
    }
    New-StarColorArchive "$folder\StarColor-$version-Win64-$stamp.zip" (Get-ManualFiles)
}

function New-ThunderstoreRelease {
    $folder=Join-Path $dest 'Thunderstore'
    [void][IO.Directory]::CreateDirectory($folder)
    $metadata=Get-Content -LiteralPath "$root\thunderstore\manifest.json" -Raw -Encoding UTF8 | ConvertFrom-Json
    $metadata | Add-Member -MemberType NoteProperty -Name version_number -Value $version -Force
    if ($metadata.name -cne 'StarColor' -or $metadata.description.Length -gt 250 -or
        $metadata.version_number -notmatch '^\d+\.\d+\.\d+$' -or
        $metadata.dependencies -isnot [array] -or !$metadata.dependencies.Length) {throw 'Invalid Thunderstore metadata'}
    foreach ($dependency in $metadata.dependencies) {
        if ($dependency -notmatch '^[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+$') {throw "Invalid dependency $dependency"}
    }
    $icon="$root\thunderstore\icon.png"
    $png=[IO.File]::ReadAllBytes($icon)
    if ($png.Length -lt 33 -or $png.Length -gt 6MB -or
        [BitConverter]::ToString($png,0,24) -ne '89-50-4E-47-0D-0A-1A-0A-00-00-00-0D-49-48-44-52-00-00-01-00-00-00-01-00') {
        throw 'Expected a 256x256 PNG icon'
    }
    $manifest=Join-Path $folder 'manifest.json'
    [IO.File]::WriteAllText($manifest,($metadata | ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
    $entries=[ordered]@{
        'manifest.json'=$manifest
        'icon.png'=$icon
        'README.md'=$manual
        'LICENSE.md'=$licenseFile
        'CHANGELOG.md'="$root\thunderstore\CHANGELOG.md"
        'plugins/StarColor/StarColor.dll'=$dll
    }
    New-StarColorArchive "$folder\StarColor-$version-Thunderstore-$stamp.zip" $entries
}
