[CmdletBinding()]
param(
    [string]$GameDir=$env:SILKSONG_GAME,
    [switch]$Install,
    [switch]$Nexus,
    [switch]$Thunderstore,
    [switch]$RebuildShader,
    [switch]$Test,
    [string]$OutputDir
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
if ($Install -and (Get-Process -Name 'Hollow Knight Silksong' -ErrorAction SilentlyContinue)) {
    throw 'Close Silksong before installing.'
}
if ($Test) {
    & dotnet run --project "$root\tests\StarColor.Tests.csproj" -c Release
    if ($LASTEXITCODE -ne 0) {throw 'Palette checks failed'}
}
$oldestBundle=(@('starcolor','astral') | ForEach-Object { [IO.File]::GetLastWriteTimeUtc("$root\assets\$_.bundle") } | Sort-Object | Select-Object -First 1)
if ($RebuildShader -or
    (Get-Item "$root\shader\*.hlsl","$root\shader\build.py" | Where-Object {$_.LastWriteTimeUtc -gt $oldestBundle})) {
    $python="$root\.venv\Scripts\python.exe"
    if (!(Test-Path -LiteralPath $python)) {$python='python'}
    & $python "$root\shader\build.py" $GameDir
    if ($LASTEXITCODE -ne 0) {throw 'Shader compilation failed. Check shader/requirements.txt and Windows SDK fxc.'}
}
& dotnet build "$root\StarColor.csproj" -c Release "-p:GameDir=$GameDir" --nologo
if ($LASTEXITCODE -ne 0) {throw 'StarColor compilation failed'}
$dll="$root\bin\Release\netstandard2.1\StarColor.dll"
$version=[Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
$dest=if ($OutputDir) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir) } else { "$root\dist" }
[void][IO.Directory]::CreateDirectory($dest)
Copy-Item -LiteralPath $dll -Destination "$dest\StarColor.dll" -Force
$manual="$root\packaging\README.md"
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss'
. "$root\packaging\Publish.ps1"
if ($Nexus) {New-NexusRelease}
if ($Thunderstore) {New-ThunderstoreRelease}
if (!$Nexus -and !$Thunderstore -and !$Install) {
    New-StarColorArchive "$dest\StarColor-$version-$stamp.zip" (Get-ManualFiles)
}
if ($Install) {
    if (Get-Process -Name 'Hollow Knight Silksong' -ErrorAction SilentlyContinue) {throw 'Close Silksong before installing.'}
    $target="$GameDir\BepInEx\plugins\StarColor"
    [void][IO.Directory]::CreateDirectory($target)
    Copy-Item -LiteralPath $dll -Destination "$target\StarColor.dll" -Force
    Copy-Item -LiteralPath $manual -Destination "$target\README.md" -Force
    Copy-Item -LiteralPath $licenseFile -Destination "$target\LICENSE" -Force
    if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath "$target\StarColor.dll").Hash) {throw 'Install hash mismatch'}
    Write-Output "Installed $target"
}
