[CmdletBinding()]
param(
    [string]$GameDir=$env:SILKSONG_GAME,
    [switch]$Install,
    [switch]$Nexus,
    [switch]$Thunderstore,
    [switch]$Test
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$local="$root\GameDir.local.txt"
if (!$GameDir -and (Test-Path -LiteralPath $local)) {
    $GameDir=[IO.File]::ReadAllText($local).Trim()
}
if (!$GameDir) {throw 'Set -GameDir, SILKSONG_GAME or GameDir.local.txt.'}
$GameDir=(Resolve-Path -LiteralPath $GameDir).Path
if (!(Test-Path -LiteralPath "$GameDir\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll")) {
    throw "Missing PC game assemblies in $GameDir"
}
if (!(Test-Path -LiteralPath "$GameDir\BepInEx\core\BepInEx.dll")) {
    throw "BepInEx 5 is required in $GameDir"
}
if ($Test) {
    & dotnet run --project "$root\tests\SilkHealthBars.Tests.csproj" -c Release
    if ($LASTEXITCODE -ne 0) {throw 'Health bar checks failed'}
}
& dotnet build "$root\SilkHealthBars.csproj" -c Release "-p:GameDir=$GameDir" --nologo
if ($LASTEXITCODE -ne 0) {throw 'SilkHealthBars compilation failed'}
$dll="$root\bin\Release\netstandard2.1\SilkHealthBars.dll"
$version=[Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
$dest="$root\dist"
[void][IO.Directory]::CreateDirectory($dest)
Copy-Item -LiteralPath $dll -Destination "$dest\SilkHealthBars.dll" -Force
$manual="$root\packaging\README.md"
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss'
. "$root\packaging\Publish.ps1"
if ($Nexus) {New-NexusRelease}
if ($Thunderstore) {New-ThunderstoreRelease}
if (!$Nexus -and !$Thunderstore -and !$Install) {
    New-SilkHealthBarsArchive "$dest\SilkHealthBars-$version-$stamp.zip" (Get-ManualFiles)
}
if ($Install) {
    $target="$GameDir\BepInEx\plugins\SilkHealthBars"
    $running=Get-Process -Name 'Hollow Knight Silksong' -ErrorAction SilentlyContinue
    $existing=Get-ChildItem -LiteralPath "$GameDir\BepInEx\plugins" -File -Recurse -Filter SilkHealthBars.dll -ErrorAction SilentlyContinue
    foreach ($item in $existing) {
        if ($item.DirectoryName -ne $target) {throw "Existing installation in a different folder: $($item.FullName)"}
        if ($running -and (Get-FileHash -LiteralPath $item.FullName).Hash -ne (Get-FileHash -LiteralPath $dll).Hash) {
            throw 'Close Silksong before updating a loaded DLL.'
        }
    }
    [void][IO.Directory]::CreateDirectory($target)
    if (!$running -or !$existing) {
        Copy-Item -LiteralPath $dll -Destination "$target\SilkHealthBars.dll" -Force
    }
    if ($running) {Write-Output 'Restart the game to load the new plugin.'}
    Copy-Item -LiteralPath $manual -Destination "$target\README.md" -Force
    Copy-Item -LiteralPath $licenseFile -Destination "$target\LICENSE" -Force
    if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath "$target\SilkHealthBars.dll").Hash) {throw 'Install hash mismatch'}
    Write-Output "Installed $target"
}
