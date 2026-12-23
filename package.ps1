# Builds the release zip: release\DoW4-BeamColours-<version>.zip (BepInEx\plugins\DoW4.BeamColours\... and the updater in
# BepInEx\patchers\DoW4.BeamColours\), its SHA-256 and the DLLs', and release\release-notes.md for the GitHub release
# (the distribute workflow sends the same zip to Nexus; the players' updaters read the GitHub release and its SHA-256 lines).
# The build needs the BepInEx interop assemblies of an installed game and the shared source in
# ..\..\dow4painter.com\mod\BeamColours (github.com/Uriel1339/dow4painter-ingame), so releases are built on a PC.
#   .\package.ps1                     version from the csproj
#   .\package.ps1 -Notes changes.md   prepend a changelog to the release notes (e.g. release\notes-<version>.md)
# Then: gh release create v<version> release\DoW4-BeamColours-<version>.zip -F release\release-notes.md
param(
  [string]$Notes = ""
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$proj = Join-Path $root "Beams.csproj"
$version = ([xml](Get-Content $proj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$plugin = Select-String -Path (Join-Path $root "Plugin.cs") -Pattern 'Version = "([^"]+)"'
if ($plugin.Matches[0].Groups[1].Value -ne $version) {
  throw "Plugin.cs says $($plugin.Matches[0].Groups[1].Value), the csproj says $version"
}
# The updater (a preloader patcher, Updater\) carries the same version: BepInEx logs its attribute.
$updaterProj = Join-Path $root "Updater\BeamColours.Updater.csproj"
$updaterVersion = ([xml](Get-Content $updaterProj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$updaterAttr = Select-String -Path (Join-Path $root "Updater\Updater.cs") -Pattern 'PatcherPluginInfo\([^)]*"([0-9.]+)"\)'
if ($updaterVersion -ne $version -or $updaterAttr.Matches[0].Groups[1].Value -ne $version) {
  throw "the updater says $updaterVersion / $($updaterAttr.Matches[0].Groups[1].Value), the csproj says $version"
}

# No debug info: it would carry this PC's build folder (user name) into the public DLLs.
dotnet build $proj -c Release -p:SkipCopyToGame=true -p:DebugType=none -p:DebugSymbols=false --no-incremental | Out-Host
if ($LASTEXITCODE -ne 0) { throw "build failed" }
$out = Join-Path $root "bin\Release\net6.0"

dotnet build $updaterProj -c Release -p:SkipCopyToGame=true -p:DebugType=none -p:DebugSymbols=false --no-incremental | Out-Host
if ($LASTEXITCODE -ne 0) { throw "updater build failed" }
$updaterDll = Join-Path $root "Updater\bin\Release\net6.0\DoW4.BeamColours.Updater.dll"
# A release build has GitHub's address built in as one constant; only the tests' build (UPDATER_TEST) can change it.
# (The DLL's strings are UTF-16 at odd or even offsets: read it both ways.)
$updaterBytes = [IO.File]::ReadAllBytes($updaterDll)
$updaterText = [Text.Encoding]::Unicode.GetString($updaterBytes) + [Text.Encoding]::Unicode.GetString($updaterBytes, 1, $updaterBytes.Length - 1)
if (-not $updaterText.Contains("https://api.github.com/repos/Uriel1339/dow4-beam-colours/releases/latest")) {
  throw "the updater DLL has no fixed GitHub address (built with UPDATER_TEST?)"
}
# Nothing of this PC in the DLLs: user folders, the Windows user name (ASCII or UTF-16, at odd or even offsets).
foreach ($file in @((Join-Path $out "DoW4.BeamColours.dll"), $updaterDll)) {
  $bytes = [IO.File]::ReadAllBytes($file)
  $ascii = [Text.Encoding]::ASCII.GetString($bytes)
  $utf16 = [Text.Encoding]::Unicode.GetString($bytes) + [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1)
  foreach ($s in @("\Users\", "/Users/", "OneDrive", "dow4-mods", $env:USERNAME)) {
    if ($s -and ($ascii.Contains($s) -or $utf16.Contains($s))) { throw "$(Split-Path $file -Leaf) contains '$s'" }
  }
}

$release = Join-Path $root "release"
$stage = Join-Path $release "stage"
$target = Join-Path $stage "BepInEx\plugins\DoW4.BeamColours"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $out "DoW4.BeamColours.dll") $target
# The Necron lightning shader (Lightning.cs loads it from next to the DLL), built with the Painter's shaders\build.sh.
$bundle = Join-Path $root "bundles\dow4-beamcolours"
if (-not (Test-Path $bundle)) { throw "no shader bundle at $bundle" }
Copy-Item $bundle $target
Copy-Item (Join-Path $root "README.md") $target
$patcherTarget = Join-Path $stage "BepInEx\patchers\DoW4.BeamColours"
New-Item -ItemType Directory -Force $patcherTarget | Out-Null
Copy-Item $updaterDll $patcherTarget

$zip = Join-Path $release "DoW4-BeamColours-$version.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage "BepInEx") -DestinationPath $zip
$zipHash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
$dllHash = (Get-FileHash (Join-Path $target "DoW4.BeamColours.dll") -Algorithm SHA256).Hash.ToLower()
$updaterHash = (Get-FileHash (Join-Path $patcherTarget "DoW4.BeamColours.Updater.dll") -Algorithm SHA256).Hash.ToLower()
Remove-Item $stage -Recurse -Force

$body = ""
if ($Notes -ne "") { $body = (Get-Content $Notes -Raw).Trim() + "`n`n" }
$body += @"
**Requirements:** the [BepInEx Pack for Dawn of War IV](https://www.nexusmods.com/warhammer40000dawnofwariv/mods/2). Optional: [DoW4Painter.com Integration](https://www.nexusmods.com/warhammer40000dawnofwariv/mods/37) for colours per Army Painter scheme.

**Install:** extract the zip into the folder that contains ``DawnOfWar4.exe``. Updating: extract over the old version (your colours.json stays).

**Auto-update (0.4.1 and later):** before the game starts, the mod checks GitHub at most every 6 hours and installs a newer release, checked against the SHA-256 below. It only replaces its own files in ``BepInEx\plugins\DoW4.BeamColours`` and ``BepInEx\patchers\DoW4.BeamColours``. To turn it off, set ``AutoUpdate = false`` in ``BepInEx\config\com.dow4painter.beamcolours.updater.cfg``.

**SHA-256**
- ``DoW4-BeamColours-$version.zip``: ``$zipHash``
- ``BepInEx/plugins/DoW4.BeamColours/DoW4.BeamColours.dll``: ``$dllHash``
- ``BepInEx/patchers/DoW4.BeamColours/DoW4.BeamColours.Updater.dll``: ``$updaterHash``

Check a download in PowerShell with ``Get-FileHash <file>``.
"@
$body | Set-Content (Join-Path $release "release-notes.md")

# The updater's tests (a fake GitHub on localhost: newer installs, same version and wrong SHA-256 install nothing, nothing
# outside the mod's folders is written), the last one with this zip and these notes.
dotnet run --project (Join-Path $root "Updater\Tests") -- $zip (Join-Path $release "release-notes.md") | Out-Host
if ($LASTEXITCODE -ne 0) { throw "the updater's tests failed: don't publish this zip" }
Write-Host "zip:   $zip"
Write-Host "sha256 zip $zipHash"
Write-Host "sha256 dll $dllHash"
Write-Host "sha256 updater $updaterHash"
Write-Host "notes: $(Join-Path $release 'release-notes.md')"
